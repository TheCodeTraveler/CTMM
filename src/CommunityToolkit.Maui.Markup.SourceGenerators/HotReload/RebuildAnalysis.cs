// The Analyzers project compiles this file too, so that the generator and the analyzer can never disagree
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

enum RebuildFailureReason
{
	NotPartial,
	FileLocalClass,
	ConstructorParameter,
	SharedLocal,
	SetBindingWithLambda,
	// C# assigns a get-only property in a constructor only, so the copy wouldn't compile
	GetOnlyPropertyAssigned,
	ContentInsideOtherCode,
	DifferentContent,
	NoContent
}

/// <summary>Why a class with the attribute gets no rebuild</summary>
/// <param name="Reason">What stops the rebuild</param>
/// <param name="Location">Where to report it</param>
/// <param name="MessageArguments">The class name, then the name of the parameter, local or class that the reason is about, when there is one</param>
/// <param name="Constructor">The constructor that holds <paramref name="Statement"/></param>
/// <param name="Statement">The top-level statement, or the expression of an expression-bodied constructor, that the reason is about</param>
/// <param name="Symbols">The parameters or locals that the reason is about</param>
sealed record RebuildFailure(
	RebuildFailureReason Reason,
	Location Location,
	ImmutableArray<string> MessageArguments,
	ConstructorDeclarationSyntax? Constructor,
	SyntaxNode? Statement,
	ImmutableArray<ISymbol> Symbols)
{
	/// <summary>The statement and the local declarations that it needs, for <see cref="RebuildFailureReason.ConstructorParameter"/> and <see cref="RebuildFailureReason.SetBindingWithLambda"/></summary>
	public ImmutableArray<SyntaxNode> CopiedNodes { get; init; } = [];

	/// <summary>The member access that the copy uses for each constructor parameter that a readonly member keeps, for <see cref="RebuildFailureReason.SetBindingWithLambda"/></summary>
	public ImmutableDictionary<ISymbol, string> KeptParameters { get; init; } = ImmutableDictionary<ISymbol, string>.Empty;
}

/// <param name="Context">A node in the file that holds the copied code, whose usings, namespaces and containing types the copy needs</param>
/// <param name="Statements">The local declarations and then the statement, ready for an init accessor</param>
sealed record RebuildCopy(SyntaxNode Context, ImmutableArray<string> Statements);

/// <summary>Both properties are null when there is nothing to generate and nothing to report: the class uses the rebuild of its base class</summary>
sealed record RebuildResult(RebuildCopy? Copy, RebuildFailure? Failure);

/// <summary>Finds what to run again after a Hot Reload for a class with <c>[RebuildOnHotReload]</c></summary>
sealed class RebuildAnalysis
{
	public const string AttributeName = "CommunityToolkit.Maui.Markup.RebuildOnHotReloadAttribute";
	public const string InterfaceName = "CommunityToolkit.Maui.Markup.__IRebuildOnHotReload";

	static readonly RebuildResult inheritedRebuild = new(null, null);

	readonly INamedTypeSymbol type;
	readonly Compilation compilation;
	readonly CancellationToken token;
	readonly Dictionary<ISymbol, bool> methodsSettingContent = new(SymbolEqualityComparer.Default);

	RebuildAnalysis(INamedTypeSymbol type, Compilation compilation, CancellationToken token)
	{
		this.type = type;
		this.compilation = compilation;
		this.token = token;
	}

	public static RebuildResult Analyze(INamedTypeSymbol type, Compilation compilation, CancellationToken token) =>
		new RebuildAnalysis(type, compilation, token).Analyze();

	public static bool HasAttribute(INamedTypeSymbol type) => type.GetAttributes().Any(static attribute => attribute.AttributeClass?.ToDisplayString() is AttributeName);

	RebuildResult Analyze()
	{
		var (candidates, otherCode) = FindContentStatements();
		var calledByBaseConstructor = candidates.Count is 0 && otherCode is null ? FindMethodCalledByBaseConstructor() : null;

		if (candidates.Count is 0 && otherCode is null && calledByBaseConstructor is null)
		{
			return InheritsRebuild() ? inheritedRebuild : Fail(RebuildFailureReason.NoContent, GetClassNameLocation());
		}

		if (GetTypeAndContainingTypes().Any(static current => current.IsFileLocal))
		{
			return Fail(RebuildFailureReason.FileLocalClass, GetClassNameLocation());
		}

		if (GetTypeAndContainingTypes().FirstOrDefault(IsNotPartial) is INamedTypeSymbol notPartial)
		{
			return Fail(RebuildFailureReason.NotPartial, GetClassNameLocation(), detail: notPartial.Name);
		}

		if (otherCode is (ConstructorDeclarationSyntax constructorWithOtherCode, SyntaxNode otherStatement, ExpressionSyntax site))
		{
			return Fail(RebuildFailureReason.ContentInsideOtherCode, site.GetLocation(), constructorWithOtherCode, otherStatement);
		}

		if (calledByBaseConstructor is not null)
		{
			var name = calledByBaseConstructor.Name switch
			{
				"value" => "this.value",
				var other => Escape(other)
			};

			return new(new(GetAttributedDeclaration(), [$"{name}();"]), null);
		}

		if (candidates.GroupBy(static candidate => candidate.Constructor).FirstOrDefault(static group => group.Count() > 1) is IGrouping<ConstructorDeclarationSyntax, (ConstructorDeclarationSyntax Constructor, SyntaxNode Statement)> several)
		{
			return FailForDifferentContent(several.ElementAt(1));
		}

		RebuildCopy? copy = null;
		var copyText = "";
		foreach (var candidate in candidates)
		{
			var result = CreateCopy(candidate.Constructor, candidate.Statement);
			if (result.Copy is not RebuildCopy current)
			{
				return result;
			}

			var currentText = GetTokenText(current.Statements);
			if (copy is null)
			{
				(copy, copyText) = (current, currentText);
			}
			else if (!string.Equals(copyText, currentText, StringComparison.Ordinal))
			{
				return FailForDifferentContent(candidate);
			}
		}

		return new(copy, null);
	}

	RebuildResult Fail(RebuildFailureReason reason, Location location, ConstructorDeclarationSyntax? constructor = null, SyntaxNode? statement = null, string? detail = null, ImmutableArray<ISymbol> symbols = default, ImmutableArray<SyntaxNode> copiedNodes = default, ImmutableDictionary<ISymbol, string>? keptParameters = null)
	{
		var className = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
		ImmutableArray<string> arguments = detail is null ? [className] : [className, detail];

		return new(null, new(reason, location, arguments, constructor, statement, symbols.IsDefault ? [] : symbols)
		{
			CopiedNodes = copiedNodes.IsDefault ? [] : copiedNodes,
			KeptParameters = keptParameters ?? ImmutableDictionary<ISymbol, string>.Empty
		});
	}

	RebuildResult FailForDifferentContent((ConstructorDeclarationSyntax Constructor, SyntaxNode Statement) second)
	{
		var site = FindContentSites(second.Statement).First();
		return Fail(RebuildFailureReason.DifferentContent, site.GetLocation(), second.Constructor, second.Statement);
	}

	// Comments and line breaks don't make two statements different
	static string GetTokenText(ImmutableArray<string> statements) =>
		string.Join(" ", statements.SelectMany(static statement => SyntaxFactory.ParseTokens(statement)).Select(static token => token.Text));

	SemanticModel GetModel(SyntaxNode node)
	{
#pragma warning disable RS1030 // The copied code can come from any file of the class, or of a base class
		return compilation.GetSemanticModel(node.SyntaxTree);
#pragma warning restore RS1030
	}

	ISymbol? GetSymbol(SyntaxNode node) => GetModel(node).GetSymbolInfo(node, token).Symbol;

	IEnumerable<INamedTypeSymbol> GetTypeAndBaseTypes()
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			yield return current;
		}
	}

	IEnumerable<INamedTypeSymbol> GetTypeAndContainingTypes()
	{
		for (var current = type; current is not null; current = current.ContainingType)
		{
			yield return current;
		}
	}

	bool IsMemberOfThisType(ISymbol member) =>
		GetTypeAndBaseTypes().Any(current => SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, member.ContainingType?.OriginalDefinition));

	bool IsNotPartial(INamedTypeSymbol current) => current.DeclaringSyntaxReferences
		.Select(reference => reference.GetSyntax(token))
		.OfType<TypeDeclarationSyntax>()
		.Any(static declaration => !declaration.Modifiers.Any(SyntaxKind.PartialKeyword));

	ClassDeclarationSyntax GetAttributedDeclaration()
	{
		var attribute = type.GetAttributes().First(static attribute => attribute.AttributeClass?.ToDisplayString() is AttributeName);
		var syntax = attribute.ApplicationSyntaxReference?.GetSyntax(token);

		return syntax?.FirstAncestorOrSelf<ClassDeclarationSyntax>()
			?? type.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(token)).OfType<ClassDeclarationSyntax>().First();
	}

	Location GetClassNameLocation() => GetAttributedDeclaration().Identifier.GetLocation();

	IEnumerable<ConstructorDeclarationSyntax> GetConstructors(INamedTypeSymbol current) => current.InstanceConstructors
		.SelectMany(static constructor => constructor.DeclaringSyntaxReferences)
		.Select(reference => reference.GetSyntax(token))
		.OfType<ConstructorDeclarationSyntax>()
		.OrderBy(static constructor => constructor.SyntaxTree.FilePath, StringComparer.Ordinal)
		.ThenBy(static constructor => constructor.SpanStart);

	static IEnumerable<SyntaxNode> GetTopLevelNodes(BaseMethodDeclarationSyntax method) => method.ExpressionBody is ArrowExpressionClauseSyntax arrow
		? [arrow.Expression]
		: method.Body?.Statements ?? Enumerable.Empty<SyntaxNode>();

	// The assignments of Content, and the calls that are statements and whose method sets Content. A lambda or a local function doesn't run with the code around it
	IEnumerable<ExpressionSyntax> FindContentSites(SyntaxNode node) =>
		node.DescendantNodesAndSelf(static child => child is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
			.OfType<ExpressionSyntax>()
			.Where(expression => expression switch
			{
				AssignmentExpressionSyntax { Parent: not InitializerExpressionSyntax } assignment => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsContent(assignment.Left),
				InvocationExpressionSyntax { Parent: ExpressionStatementSyntax or ArrowExpressionClauseSyntax } call => CallsContentSetter(call),
				_ => false
			});

	bool IsContent(ExpressionSyntax target)
	{
		var name = target switch
		{
			IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
			MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } member => member.Name.Identifier.ValueText,
			_ => ""
		};

		return name is "Content" && GetSymbol(target) is ISymbol symbol and (IPropertySymbol or IFieldSymbol) && IsMemberOfThisType(symbol);
	}

	bool CallsContentSetter(InvocationExpressionSyntax call)
	{
		if (call.Expression is not (SimpleNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax })
			|| GetSymbol(call) is not IMethodSymbol { IsStatic: false, MethodKind: MethodKind.Ordinary } method
			|| !IsMemberOfThisType(method))
		{
			return false;
		}

		var isBaseCall = call.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax };
		return SetsContent(isBaseCall ? method : GetImplementation(method));
	}

	// The method that a virtual call runs on an object of this class
	IMethodSymbol GetImplementation(IMethodSymbol method) => GetTypeAndBaseTypes()
		.SelectMany(current => current.GetMembers(method.Name).OfType<IMethodSymbol>())
		.FirstOrDefault(candidate => GetOverriddenMethods(candidate).Contains(method.OriginalDefinition, SymbolEqualityComparer.Default)) ?? method;

	static IEnumerable<ISymbol> GetOverriddenMethods(IMethodSymbol method)
	{
		for (var current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
		{
			yield return current.OriginalDefinition;
		}
	}

	bool SetsContent(IMethodSymbol method)
	{
		var definition = method.OriginalDefinition;
		if (methodsSettingContent.TryGetValue(definition, out var setsContent))
		{
			return setsContent;
		}

		// Methods that call each other end here
		methodsSettingContent[definition] = false;

		return methodsSettingContent[definition] = (definition.PartialImplementationPart ?? definition).DeclaringSyntaxReferences
			.Select(reference => reference.GetSyntax(token))
			.OfType<MethodDeclarationSyntax>()
			.SelectMany(static declaration => declaration.ExpressionBody is ArrowExpressionClauseSyntax arrow
				? [arrow.Expression]
				: declaration.Body is BlockSyntax body ? [body] : Enumerable.Empty<SyntaxNode>())
			.Any(node => FindContentSites(node).Any());
	}

	bool IsContentSite(ExpressionSyntax expression) => FindContentSites(expression).Contains(expression);

	// Running such a statement again does nothing but set Content
	bool OnlySetsContent(SyntaxNode node) => node switch
	{
		ExpressionSyntax expression => IsContentSite(expression),
		ExpressionStatementSyntax statement => IsContentSite(statement.Expression),
		BlockSyntax block => block.Statements.All(OnlySetsContent),
		IfStatementSyntax condition => OnlySetsContent(condition.Statement) && (condition.Else is null || OnlySetsContent(condition.Else.Statement)),
		SwitchStatementSyntax switchStatement => switchStatement.Sections.All(section => section.Statements.All(OnlySetsContent)),
		// Only a switch can hold one here, because a statement with a loop is never copied
		BreakStatementSyntax or EmptyStatementSyntax => true,
		_ => false
	};

	(List<(ConstructorDeclarationSyntax Constructor, SyntaxNode Statement)> Candidates, (ConstructorDeclarationSyntax, SyntaxNode, ExpressionSyntax)? OtherCode) FindContentStatements()
	{
		var candidates = new List<(ConstructorDeclarationSyntax, SyntaxNode)>();
		(ConstructorDeclarationSyntax, SyntaxNode, ExpressionSyntax)? otherCode = null;

		foreach (var constructor in GetConstructors(type))
		{
			foreach (var node in GetTopLevelNodes(constructor))
			{
				if (FindContentSites(node).FirstOrDefault() is not ExpressionSyntax site)
				{
					continue;
				}

				if (OnlySetsContent(node))
				{
					candidates.Add((constructor, node));
				}
				else
				{
					otherCode ??= (constructor, node, site);
				}
			}
		}

		return (candidates, otherCode);
	}

	// The constructor of a base class calls an abstract or virtual method, and this class overrides it to set Content
	IMethodSymbol? FindMethodCalledByBaseConstructor() => GetTypeAndBaseTypes().Skip(1)
		.SelectMany(GetConstructors)
		.SelectMany(static constructor => GetTopLevelNodes(constructor))
		.Select(static node => node is ExpressionStatementSyntax statement ? statement.Expression : node)
		.OfType<InvocationExpressionSyntax>()
		.Select(GetSymbol)
		.OfType<IMethodSymbol>()
		.Where(static method => method is { Parameters.IsEmpty: true } && (method.IsAbstract || method.IsVirtual || method.IsOverride))
		.Select(method => GetImplementation(method))
		.FirstOrDefault(method => method.IsOverride && SetsContent(method));

	bool InheritsRebuild()
	{
		for (var current = type.BaseType; current is not null; current = current.BaseType)
		{
			// A class from another assembly has no source, but it has the interface when it was generated
			if (current.DeclaringSyntaxReferences.IsEmpty)
			{
				if (current.AllInterfaces.Any(static implemented => implemented.ToDisplayString() is InterfaceName))
				{
					return true;
				}
			}
			else if (HasAttribute(current) && new RebuildAnalysis(current.OriginalDefinition, compilation, token).SetsContentItself())
			{
				return true;
			}
		}

		return false;
	}

	bool SetsContentItself()
	{
		var (candidates, otherCode) = FindContentStatements();
		return candidates.Count > 0 || otherCode is not null || FindMethodCalledByBaseConstructor() is not null;
	}

	RebuildResult CreateCopy(ConstructorDeclarationSyntax constructor, SyntaxNode statement)
	{
		var model = GetModel(constructor);
		var nodes = new List<SyntaxNode> { statement };

		// Grows while it is read: a copied declaration can use further locals
		for (var index = 0; index < nodes.Count; index++)
		{
			foreach (var name in nodes[index].DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
			{
				if (GetSymbol(name) is not ISymbol local || !IsLocal(local)
					|| local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(token) is not SyntaxNode declaration
					|| !constructor.Span.Contains(declaration.Span)
					|| nodes.Any(node => node.Span.Contains(declaration.Span)))
				{
					continue;
				}

				var declaringStatement = declaration.AncestorsAndSelf().FirstOrDefault(ancestor => ancestor.Parent == constructor.Body);
				if (declaringStatement is not (LocalDeclarationStatementSyntax or LocalFunctionStatementSyntax))
				{
					return Fail(RebuildFailureReason.SharedLocal, name.GetLocation(), constructor, statement, local.Name, [local]);
				}

				nodes.Add(declaringStatement);
			}
		}

		if (FindSharedLocal(constructor, statement, nodes) is (ISymbol shared, Location sharedLocation))
		{
			return Fail(RebuildFailureReason.SharedLocal, sharedLocation, constructor, statement, shared.Name, [shared]);
		}

		var members = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
		var unkeptParameters = new List<(IParameterSymbol Parameter, Location Location)>();
		var parameters = model.GetDeclaredSymbol(constructor, token)?.Parameters ?? [];
		foreach (var name in nodes.SelectMany(static node => node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()))
		{
			if (name.Parent is NameColonSyntax || GetSymbol(name) is not IParameterSymbol parameter || !parameters.Contains(parameter, SymbolEqualityComparer.Default) || IsInsideNameOf(name)
				|| members.ContainsKey(parameter) || unkeptParameters.Any(unkept => SymbolEqualityComparer.Default.Equals(unkept.Parameter, parameter)))
			{
				continue;
			}

			if (FindMemberThatKeeps(parameter, constructor, statement, nodes) is ISymbol member)
			{
				members.Add(parameter, $"this.{Escape(member.Name)}");
			}
			else
			{
				unkeptParameters.Add((parameter, name.GetLocation()));
			}
		}

		// Comes before the check of the parameters, because moving the UI into a method also keeps them
		if (nodes.SelectMany(static node => node.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>()).FirstOrDefault(IsMauiBindingWithLambda) is InvocationExpressionSyntax call)
		{
			return Fail(RebuildFailureReason.SetBindingWithLambda, call.GetLocation(), constructor, statement, symbols: [.. unkeptParameters.Select(static unkept => (ISymbol)unkept.Parameter)],
				copiedNodes: [.. nodes], keptParameters: members.ToImmutableDictionary(SymbolEqualityComparer.Default));
		}

		if (unkeptParameters.Count > 0)
		{
			var (parameter, location) = unkeptParameters[0];
			return Fail(RebuildFailureReason.ConstructorParameter, location, constructor, statement, parameter.Name, [.. unkeptParameters.Select(static unkept => (ISymbol)unkept.Parameter)], copiedNodes: [.. nodes]);
		}

		foreach (var node in nodes)
		{
			if (node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().FirstOrDefault(IsAssignedGetOnlyProperty) is IdentifierNameSyntax property)
			{
				return Fail(RebuildFailureReason.GetOnlyPropertyAssigned, property.GetLocation(), constructor, statement, property.Identifier.ValueText);
			}
		}

		var rewriter = new CopyRewriter(model, members, token);
		return new(new(constructor, [.. nodes.OrderBy(static node => node.SpanStart).Select(node => Write(rewriter, node))]), null);
	}

	static string Write(CopyRewriter rewriter, SyntaxNode node)
	{
		var text = rewriter.Visit(node).ToString();
		return node is ExpressionSyntax ? $"{text};" : text;
	}

	static bool IsLocal(ISymbol symbol) => symbol is ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction };

	// A local that the copy declares must not be used by the code that doesn't run again
	(ISymbol, Location)? FindSharedLocal(ConstructorDeclarationSyntax constructor, SyntaxNode statement, List<SyntaxNode> nodes)
	{
		var model = GetModel(constructor);
		var declared = new HashSet<ISymbol>(
			nodes.SelectMany(static node => node.DescendantNodesAndSelf())
				.Where(static node => node is VariableDeclaratorSyntax or SingleVariableDesignationSyntax or LocalFunctionStatementSyntax or ForEachStatementSyntax)
				.Select(node => model.GetDeclaredSymbol(node, token))
				.OfType<ISymbol>()
				.Where(IsLocal),
			SymbolEqualityComparer.Default);

		var useOutside = constructor.DescendantNodes().OfType<IdentifierNameSyntax>()
			.FirstOrDefault(name => !nodes.Any(node => node.Span.Contains(name.Span)) && GetSymbol(name) is ISymbol symbol && declared.Contains(symbol));

		if (useOutside is null || GetSymbol(useOutside) is not ISymbol shared)
		{
			return null;
		}

		var useInStatement = statement.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
			.FirstOrDefault(name => SymbolEqualityComparer.Default.Equals(GetSymbol(name), shared));

		return (shared, (useInStatement ?? useOutside).GetLocation());
	}

	static bool IsInsideNameOf(IdentifierNameSyntax name) =>
		name.Parent is ArgumentSyntax { Parent.Parent: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" } } };

	ISymbol? FindMemberThatKeeps(IParameterSymbol parameter, ConstructorDeclarationSyntax constructor, SyntaxNode statement, List<SyntaxNode> nodes)
	{
		foreach (var earlier in constructor.Body?.Statements.TakeWhile(earlier => earlier != statement) ?? [])
		{
			if (earlier is not ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { Right: IdentifierNameSyntax value } assignment }
				|| !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
				|| assignment.Left is not (IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax })
				|| !SymbolEqualityComparer.Default.Equals(GetSymbol(value), parameter)
				|| GetSymbol(assignment.Left) is not ISymbol member)
			{
				continue;
			}

			var memberType = member switch
			{
				IFieldSymbol { IsReadOnly: true, IsStatic: false } field => field.Type,
				IPropertySymbol { SetMethod: null, IsStatic: false } property => property.Type,
				_ => null
			};

			if (memberType is null
				|| !SymbolEqualityComparer.Default.Equals(memberType, parameter.Type)
				|| !SymbolEqualityComparer.Default.Equals(member.ContainingType, type))
			{
				continue;
			}

			var isMemberAssignedAgain = GetConstructors(type)
				.Where(other => other == constructor || other.Initializer?.IsKind(SyntaxKind.ThisConstructorInitializer) is true)
				.Any(other => FindWrites(other, member).Any(write => !assignment.Span.Contains(write.Span)));

			var isParameterChangedLater = FindWrites(constructor, parameter).Any(write => write.SpanStart > assignment.Span.End || nodes.Any(node => node.Span.Contains(write.Span)));

			if (!isMemberAssignedAgain && !isParameterChangedLater)
			{
				return member;
			}
		}

		return null;
	}

	IEnumerable<IdentifierNameSyntax> FindWrites(SyntaxNode node, ISymbol symbol) => node.DescendantNodes().OfType<IdentifierNameSyntax>()
		.Where(name => name.Identifier.ValueText == symbol.Name && IsWritten(name) && SymbolEqualityComparer.Default.Equals(GetSymbol(name), symbol));

	static bool IsWritten(IdentifierNameSyntax name)
	{
		ExpressionSyntax target = name.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } member && member.Name == name ? member : name;

		// (first, second) = ... writes every element
		while (target.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax tuple })
		{
			target = tuple;
		}

		return target.Parent switch
		{
			AssignmentExpressionSyntax { Parent: not InitializerExpressionSyntax } assignment => assignment.Left == target,
			PrefixUnaryExpressionSyntax prefix => prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression),
			PostfixUnaryExpressionSyntax postfix => postfix.IsKind(SyntaxKind.PostIncrementExpression) || postfix.IsKind(SyntaxKind.PostDecrementExpression),
			ArgumentSyntax argument => argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword),
			RefExpressionSyntax => true,
			_ => false
		};
	}

	bool IsAssignedGetOnlyProperty(IdentifierNameSyntax name) =>
		IsWritten(name) && GetSymbol(name) is IPropertySymbol { SetMethod: null, IsStatic: false } property && IsMemberOfThisType(property);

	// .NET MAUI replaces these calls when it builds the app, but not in generated code, where they throw
	bool IsMauiBindingWithLambda(InvocationExpressionSyntax call)
	{
		if (GetSymbol(call) is not IMethodSymbol symbol)
		{
			return false;
		}

		var method = (symbol.ReducedFrom ?? symbol).OriginalDefinition;
		var isMauiBinding = (method.Name, method.ContainingType.ToDisplayString()) is
			("SetBinding", "Microsoft.Maui.Controls.BindableObjectExtensions") or ("Create", "Microsoft.Maui.Controls.Binding" or "Microsoft.Maui.Controls.BindingBase");

		return isMauiBinding && method.Parameters.Any(static parameter => parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Delegate, Name: "Func" });
	}

	static string Escape(string name) =>
		SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None && name is not "field" ? name : $"@{name}";

	// Rewrites what means something else in an init accessor of another file: parameters, and the names value and field
	sealed class CopyRewriter(SemanticModel model, Dictionary<ISymbol, string> parameterMembers, CancellationToken token) : CSharpSyntaxRewriter
	{
		public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
		{
			// nameof keeps its text, although the parameter doesn't exist in the copy and the local can get another name
			if (node is { Expression: IdentifierNameSyntax { Identifier.Text: "nameof" }, ArgumentList.Arguments: [{ Expression: IdentifierNameSyntax name }] }
				&& model.GetSymbolInfo(name, token).Symbol is IParameterSymbol or ILocalSymbol)
			{
				return SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(name.Identifier.ValueText)).WithTriviaFrom(node);
			}

			return base.VisitInvocationExpression(node);
		}

		// The directives were already applied, and the generated file doesn't have the #define lines of this one
		public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia) =>
			trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia) ? default : base.VisitTrivia(trivia);

		public override SyntaxToken VisitToken(SyntaxToken identifier)
		{
			var visited = base.VisitToken(identifier);
			if (!identifier.IsKind(SyntaxKind.IdentifierToken) || GetNewText(identifier) is not string text)
			{
				return visited;
			}

			return SyntaxFactory.Identifier(visited.LeadingTrivia, text, visited.TrailingTrivia);
		}

		string? GetNewText(SyntaxToken identifier)
		{
			var name = identifier.Parent as IdentifierNameSyntax;
			var symbol = name is not null
				? model.GetSymbolInfo(name, token).Symbol
				: identifier.Parent is SyntaxNode declaration ? model.GetDeclaredSymbol(declaration, token) : null;

			// The name of a named argument stays, also when it names a parameter of this constructor
			if (name is { Parent: not NameColonSyntax } && symbol is IParameterSymbol && parameterMembers.TryGetValue(symbol, out var member))
			{
				return member;
			}

			// The accessor has a parameter named value
			if (identifier.ValueText is "value")
			{
				if (symbol is ILocalSymbol or IRangeVariableSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction })
				{
					return "__value";
				}

				if (name is not null && symbol is IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary } && IsUnqualified(name))
				{
					if (!symbol.IsStatic)
					{
						return "this.value";
					}

					var qualified = $"{symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.value";

					// The colons of global:: would start the format of an interpolation
					return name.Parent is InterpolationSyntax ? $"({qualified})" : qualified;
				}
			}

			// field is a keyword in an accessor
			return identifier.Text is "field" ? "@field" : null;
		}

		static bool IsUnqualified(IdentifierNameSyntax name) => name.Parent switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Expression == name,
			AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left != name,
			MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
			_ => true
		};
	}
}
