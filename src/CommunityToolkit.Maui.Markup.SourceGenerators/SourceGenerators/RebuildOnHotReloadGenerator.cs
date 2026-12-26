using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

sealed record RebuildModel(string HintName, string Source);

[Generator(LanguageNames.CSharp)]
class RebuildOnHotReloadGenerator : IIncrementalGenerator
{
	const string interfaceName = "CommunityToolkit.Maui.Markup.IRebuildOnHotReload";

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var models = context.SyntaxProvider.CreateSyntaxProvider(
				static (node, _) => node is ClassDeclarationSyntax { Members.Count: > 0 } declaration && declaration.Modifiers.Any(SyntaxKind.PartialKeyword) && !declaration.Modifiers.Any(SyntaxKind.FileKeyword),
				static (context, token) => CreateModel((ClassDeclarationSyntax)context.Node, context.SemanticModel, token))
			.WithTrackingName("Rebuilds");

		// Hot Reload is off in Release apps, so they get no generated code
		var isDebug = context.CompilationProvider.Select(static (compilation, _) => compilation.Options.OptimizationLevel is OptimizationLevel.Debug);

		context.RegisterSourceOutput(models.Combine(isDebug), static (output, item) =>
		{
			if (item is (RebuildModel model, true))
			{
				output.AddSource(model.HintName, SourceText.From(model.Source, Encoding.UTF8));
			}
		});
	}

	// Only statements that always run, so nothing inside an if or a loop
	static IEnumerable<ExpressionSyntax> GetStatements(BaseMethodDeclarationSyntax method) => method.ExpressionBody is ArrowExpressionClauseSyntax arrow
		? [arrow.Expression]
		: method.Body?.Statements.OfType<ExpressionStatementSyntax>().Select(static statement => statement.Expression) ?? [];

	static bool IsContentAssignment(ExpressionSyntax expression) => expression is AssignmentExpressionSyntax assignment
		&& assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
		&& assignment.Left switch
		{
			IdentifierNameSyntax name => name.Identifier.ValueText,
			MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax or BaseExpressionSyntax } member => member.Name.Identifier.ValueText,
			_ => ""
		} is "Content";

	// A constructor sets Content itself, or calls a method of its class that does, whatever its name and in any file of the class
	static bool SetsContent(ExpressionSyntax statement, INamedTypeSymbol type, SemanticModel model, CancellationToken token) =>
		IsContentAssignment(statement)
		|| (statement is InvocationExpressionSyntax call
			&& model.GetSymbolInfo(call, token).Symbol is IMethodSymbol { IsStatic: false } method
			&& GetTypeAndBaseTypes(type).Contains(method.ContainingType, SymbolEqualityComparer.Default)
			&& SetsContent(method, token));

	static bool SetsContent(IMethodSymbol method, CancellationToken token) =>
		method.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax(token)).OfType<MethodDeclarationSyntax>().SelectMany(GetStatements).Any(IsContentAssignment);

	static IEnumerable<INamedTypeSymbol> GetTypeAndBaseTypes(INamedTypeSymbol type)
	{
		for (var current = type; current is not null; current = current.BaseType)
		{
			yield return current;
		}
	}

	static IEnumerable<ConstructorDeclarationSyntax> GetConstructors(INamedTypeSymbol type, CancellationToken token) =>
		type.InstanceConstructors.SelectMany(static constructor => constructor.DeclaringSyntaxReferences).Select(reference => reference.GetSyntax(token)).OfType<ConstructorDeclarationSyntax>();

	static RebuildModel? CreateModel(ClassDeclarationSyntax declaration, SemanticModel model, CancellationToken token)
	{
		var compilation = model.Compilation;
		if (model.GetDeclaredSymbol(declaration, token) is not INamedTypeSymbol type
			|| compilation.GetTypeByMetadataName(interfaceName) is not INamedTypeSymbol rebuildInterface
			|| !type.AllInterfaces.Contains(rebuildInterface, SymbolEqualityComparer.Default)
			|| !declaration.Ancestors().OfType<TypeDeclarationSyntax>().All(static containingType => containingType.Modifiers.Any(SyntaxKind.PartialKeyword)))
		{
			return null;
		}

		var statements = GetConstructors(type, token)
			.SelectMany(constructor => GetStatements(constructor).Where(statement => SetsContent(statement, type, compilation.GetSemanticModel(constructor.SyntaxTree), token)).Select(statement => (Constructor: constructor, Statement: statement)))
			.ToArray();

		var hintName = type.ToDisplayString().Replace('<', '{').Replace('>', '}') + ".Rebuild.g.cs";
		return statements switch
		{
			[var (constructor, statement)] when constructor.Parent == declaration && !UsesConstructorVariables(statement, constructor, model, token) => new(hintName, Emit(declaration, CopyForPropertyAccessor(statement, model, token), model)),
			[] when FindMethodCalledByBaseConstructor(type, compilation, token) is IMethodSymbol method && method.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax(token).Parent == declaration) => new(hintName, Emit(declaration, $"{method.Name}()", model)),
			_ => null
		};
	}

	// The constructor of a base page calls an abstract or virtual method, and this class overrides it to set Content
	static IMethodSymbol? FindMethodCalledByBaseConstructor(INamedTypeSymbol type, Compilation compilation, CancellationToken token)
	{
		var calledMethods = GetTypeAndBaseTypes(type).Skip(1)
			.SelectMany(baseType => GetConstructors(baseType, token))
			.SelectMany(constructor => GetStatements(constructor).OfType<InvocationExpressionSyntax>().Select(call => compilation.GetSemanticModel(constructor.SyntaxTree).GetSymbolInfo(call, token).Symbol?.OriginalDefinition))
			.ToImmutableHashSet(SymbolEqualityComparer.Default);

		return type.GetMembers().OfType<IMethodSymbol>().FirstOrDefault(method => method is { IsOverride: true, Parameters.IsEmpty: true } && GetOverriddenMethods(method).Any(calledMethods.Contains) && SetsContent(method, token));
	}

	static IEnumerable<ISymbol> GetOverriddenMethods(IMethodSymbol method)
	{
		for (var current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
		{
			yield return current.OriginalDefinition;
		}
	}

	// In a property accessor, `value` is the assigned value and `field` is a keyword, so a page's own members and variables with these names need another spelling
	static string CopyForPropertyAccessor(ExpressionSyntax statement, SemanticModel model, CancellationToken token)
	{
		var tokens = statement.DescendantTokens().Where(static identifier => identifier.IsKind(SyntaxKind.IdentifierToken) && identifier.Text is "value" or "field").ToArray();

		return statement.ReplaceTokens(tokens, (identifier, _) => identifier switch
		{
			{ Text: "field" } => SyntaxFactory.VerbatimIdentifier(identifier.LeadingTrivia, "field", "field", identifier.TrailingTrivia),
			{ Parent: IdentifierNameSyntax name } when IsUnqualifiedMember(name) && model.GetSymbolInfo(name, token).Symbol is IFieldSymbol or IPropertySymbol or IEventSymbol && model.GetSymbolInfo(name, token).Symbol is ISymbol member =>
				SyntaxFactory.Identifier(identifier.LeadingTrivia, $"{(member.IsStatic ? member.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) : "this")}.value", identifier.TrailingTrivia),
			_ => identifier
		}).ToString();

		static bool IsUnqualifiedMember(IdentifierNameSyntax name) => name.Parent switch
		{
			MemberAccessExpressionSyntax memberAccess => memberAccess.Expression == name,
			AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left != name,
			MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
			_ => true
		};
	}

	static bool UsesConstructorVariables(ExpressionSyntax statement, ConstructorDeclarationSyntax constructor, SemanticModel model, CancellationToken token) =>
		statement.DescendantNodes().OfType<IdentifierNameSyntax>()
			.Select(name => model.GetSymbolInfo(name, token).Symbol)
			.Where(static symbol => symbol is IParameterSymbol or ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction })
			.SelectMany(static symbol => symbol!.DeclaringSyntaxReferences)
			.Any(reference => constructor.Span.Contains(reference.Span) && !statement.Span.Contains(reference.Span));

	// Repeats the namespaces, usings and containing types, so that every name in the copied code means the same as in the constructor
	static string Emit(ClassDeclarationSyntax page, string statement, SemanticModel model)
	{
		var builder = new StringBuilder("// <auto-generated/>\n#pragma warning disable\n");
		builder.Append(model.GetNullableContext(page.SpanStart).AnnotationsEnabled() ? "#nullable enable\n" : "#nullable disable\n");

		var ancestors = page.Ancestors().Reverse().ToArray();
		var blocks = 0;
		foreach (var ancestor in ancestors)
		{
			switch (ancestor)
			{
				case CompilationUnitSyntax unit:
					AppendUsings(unit.Externs, unit.Usings);
					break;
				case BaseNamespaceDeclarationSyntax declaration:
					builder.Append($"namespace {declaration.Name}\n{{\n");
					AppendUsings(declaration.Externs, declaration.Usings);
					blocks++;
					break;
				case TypeDeclarationSyntax containingType:
					builder.Append($"partial {containingType.Keyword.ValueText} {containingType.Identifier}{containingType.TypeParameterList}\n{{\n");
					blocks++;
					break;
			}
		}

		builder.Append($$"""
			partial class {{page.Identifier}}{{page.TypeParameterList}} : global::{{interfaceName}}
			{
			[global::System.ComponentModel.EditorBrowsable(global::System.ComponentModel.EditorBrowsableState.Never)]
			byte __HotReloadContent
			{
			init
			{
			{{statement}};
			}
			}

			[global::System.Runtime.CompilerServices.UnsafeAccessor(global::System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = "set___HotReloadContent")]
			static extern void __SetHotReloadContent({{page.Identifier}}{{page.TypeParameterList}} element, byte ignored);

			void global::{{interfaceName}}.__RebuildContent() => __SetHotReloadContent(this, 0);
			}

			""");
		builder.Append('}', blocks);
		return builder.ToString();

		void AppendUsings(SyntaxList<ExternAliasDirectiveSyntax> externs, SyntaxList<UsingDirectiveSyntax> usings)
		{
			foreach (var directive in externs.Cast<SyntaxNode>().Concat(usings.Where(static directive => directive.GlobalKeyword.IsKind(SyntaxKind.None))))
			{
				builder.Append(directive).Append('\n');
			}
		}
	}
}
