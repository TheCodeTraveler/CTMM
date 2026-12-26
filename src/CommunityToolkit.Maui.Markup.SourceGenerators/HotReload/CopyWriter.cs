using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>Writes the code that builds the UI, so that it means the same in an init accessor of another file</summary>
/// <param name="keptValues">The member access that replaces each constructor parameter and local that the copy can't reach</param>
sealed class CopyWriter(CodeSymbols symbols, ImmutableDictionary<ISymbol, string> keptValues) : CSharpSyntaxRewriter
{
	public static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None && name is not "field" ? name : $"@{name}";

	/// <summary>Comments and line breaks don't make two copies different</summary>
	public static string GetTokenText(RebuildCopy copy) =>
		string.Join(" ", copy.Parts.SelectMany(static part => part.Statements).Select(GetTokenText));

	public static string GetTokenText(string statement) => string.Join(" ", SyntaxFactory.ParseTokens(statement).Select(static token => token.Text));

	/// <summary>A method that sets Content runs again as a whole, and Resources.Add throws when the key is already there</summary>
	public static string WriteRemovalOfResource(string key) => $"this.Resources.Remove({SymbolDisplay.FormatLiteral(key, quote: true)});";

	/// <param name="node">A statement, the expression of an expression-bodied constructor, the declaration of a field or property, or a method to call</param>
	public string Write(SyntaxNode node) => node switch
	{
		MethodDeclarationSyntax method => $"this.{Escape(method.Identifier.ValueText)}();",
		VariableDeclaratorSyntax { Initializer: EqualsValueClauseSyntax initializer } field => WriteAssignment(field.Identifier, (field.Parent as VariableDeclarationSyntax)?.Type, initializer.Value),
		PropertyDeclarationSyntax { Initializer: EqualsValueClauseSyntax initializer } property => WriteAssignment(property.Identifier, property.Type, initializer.Value),
		ExpressionSyntax => $"{Visit(node)};",
		_ => Visit(node).ToString()
	};

	string WriteAssignment(SyntaxToken member, TypeSyntax? type, ExpressionSyntax value)
	{
		// Only a declaration can start an array with { a, b }
		var creation = value is InitializerExpressionSyntax ? $"new {type} " : "";

		return $"this.{Escape(member.ValueText)} = {creation}{Visit(value)};";
	}

	public override SyntaxNode? VisitInvocationExpression(InvocationExpressionSyntax node)
	{
		// nameof keeps its text, although the parameter doesn't exist in the copy and the local can get another name
		if (StatementReader.IsNameOf(node) && FindRootOfName(node.ArgumentList.Arguments[0].Expression) is ExpressionSyntax root && symbols.GetSymbol(root) is IParameterSymbol or ILocalSymbol)
		{
			return SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(GetLastName(node.ArgumentList.Arguments[0].Expression))).WithTriviaFrom(node);
		}

		return base.VisitInvocationExpression(node);

		static ExpressionSyntax FindRootOfName(ExpressionSyntax expression) => expression is MemberAccessExpressionSyntax access ? FindRootOfName(access.Expression) : expression;

		static string GetLastName(ExpressionSyntax expression) =>
			(expression is MemberAccessExpressionSyntax access ? access.Name : expression as SimpleNameSyntax)?.Identifier.ValueText ?? "";
	}

	// new { title } names its property after the parameter
	public override SyntaxNode? VisitAnonymousObjectMemberDeclarator(AnonymousObjectMemberDeclaratorSyntax node)
	{
		var visited = base.VisitAnonymousObjectMemberDeclarator(node);

		return node.NameEquals is null && FindReplacedName(node.Expression) is string name && visited is AnonymousObjectMemberDeclaratorSyntax member
			? member.WithNameEquals(SyntaxFactory.NameEquals(Escape(name)))
			: visited;
	}

	// (title, 1) names its first element after the parameter
	public override SyntaxNode? VisitArgument(ArgumentSyntax node)
	{
		var visited = base.VisitArgument(node);

		return node is { Parent: TupleExpressionSyntax, NameColon: null } && FindReplacedName(node.Expression) is string name && visited is ArgumentSyntax element
			? element.WithNameColon(SyntaxFactory.NameColon(Escape(name)))
			: visited;
	}

	string? FindReplacedName(ExpressionSyntax expression) =>
		expression is IdentifierNameSyntax name && symbols.GetSymbol(name) is ISymbol symbol && keptValues.ContainsKey(symbol) ? symbol.Name : null;

	// The directives were already applied, and the generated file doesn't have the #define lines of this one
	public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia) =>
		trivia.IsDirective || trivia.IsKind(SyntaxKind.DisabledTextTrivia) ? default : base.VisitTrivia(trivia);

	public override SyntaxToken VisitToken(SyntaxToken identifier)
	{
		var visited = base.VisitToken(identifier);
		if (!identifier.IsKind(SyntaxKind.IdentifierToken) || FindNewText(identifier) is not string text)
		{
			return visited;
		}

		return SyntaxFactory.Identifier(visited.LeadingTrivia, text, visited.TrailingTrivia);
	}

	string? FindNewText(SyntaxToken identifier)
	{
		var name = identifier.Parent as IdentifierNameSyntax;
		var symbol = name is not null
			? symbols.GetSymbol(name)
			: identifier.Parent is SyntaxNode declaration ? symbols.GetDeclaredSymbol(declaration) : null;

		// The name of a named argument stays, also when it names a parameter of this constructor
		if (name is { Parent: not NameColonSyntax } && symbol is not null && keptValues.TryGetValue(symbol, out var member))
		{
			return member;
		}

		// The accessor has a parameter named value
		if (identifier.ValueText is "value" && FindNewTextForValue(name, symbol) is string text)
		{
			return text;
		}

		// field is a keyword in an accessor
		return identifier.Text is "field" ? "@field" : null;
	}

	static string? FindNewTextForValue(IdentifierNameSyntax? name, ISymbol? symbol)
	{
		if (symbol is ILocalSymbol or IRangeVariableSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction })
		{
			return "__value";
		}

		if (name is null || symbol is not (IFieldSymbol or IPropertySymbol or IEventSymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary }) || !IsUnqualified(name))
		{
			return null;
		}

		if (!symbol.IsStatic)
		{
			return "this.value";
		}

		var qualified = $"{symbol.ContainingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)}.value";

		// The colons of global:: would start the format of an interpolation
		return name.Parent is InterpolationSyntax ? $"({qualified})" : qualified;
	}

	static bool IsUnqualified(IdentifierNameSyntax name) => name.Parent switch
	{
		MemberAccessExpressionSyntax memberAccess => memberAccess.Expression == name,
		AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } assignment => assignment.Left != name,
		MemberBindingExpressionSyntax or NameColonSyntax or NameEqualsSyntax => false,
		_ => true
	};
}