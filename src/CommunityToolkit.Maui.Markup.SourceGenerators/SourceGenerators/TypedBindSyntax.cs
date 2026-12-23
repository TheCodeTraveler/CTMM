using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>What a typed bind must look like for the generator to resolve it. The analyzers compile this file too.</summary>
static class TypedBindSyntax
{
	// By prefix, so that the generator and the analyzer also take the methods that Markup adds later
	internal static bool IsBindMethodName(string name) => name.StartsWith("Bind", StringComparison.Ordinal);

	// Without a semantic model, and strict: Roslyn resolves every overload again for each call that passes, which costs a lot of build time
	internal static bool CouldBeTypedBind(SyntaxNode node) => node is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: string name }, ArgumentList.Arguments: var arguments }
		&& IsBindMethodName(name)
		&& arguments.Any(static argument => CouldGainFromInterception(argument));

	static bool CouldGainFromInterception(ArgumentSyntax argument)
	{
		// A converter such as date => date.Date.Year looks like a getter
		if (argument.NameColon?.Name.Identifier.ValueText is string parameterName and not ("getter" or "parameterGetter"))
		{
			return false;
		}

		return WithoutParentheses(argument.Expression) is LambdaExpressionSyntax lambda && CountMembersRead(lambda) switch
		{
			0 => false,
			// Only the calling class can use its own private setter, so the getter has to read from a class around the call
			1 => GetContextTypeNames(lambda, argument).Any(name => argument.Ancestors().OfType<TypeDeclarationSyntax>().Any(declaration => declaration.Identifier.ValueText == name)),
			_ => GetContextTypeNames(lambda, argument).Any()
		};
	}

	internal static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression)
	{
		while (expression is ParenthesizedExpressionSyntax parenthesized)
		{
			expression = parenthesized.Expression;
		}

		return expression;
	}

	// How many members a getter such as vm => vm.Address.Street reads; 0 for any other lambda
	internal static int CountMembersRead(LambdaExpressionSyntax lambda)
	{
		var parameter = lambda switch
		{
			SimpleLambdaExpressionSyntax simple => simple.Parameter,
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [ParameterSyntax onlyParameter] } => onlyParameter,
			_ => null
		};

		var count = 0;
		var body = lambda.ExpressionBody;
		while (true)
		{
			switch (body)
			{
				case ParenthesizedExpressionSyntax parenthesized:
					body = parenthesized.Expression;
					break;
				case PostfixUnaryExpressionSyntax suppression:
					body = suppression.Operand;
					break;
				case CastExpressionSyntax cast:
					body = cast.Expression;
					break;
				case MemberAccessExpressionSyntax access:
					count++;
					body = access.Expression;
					break;
				default:
					return body is IdentifierNameSyntax identifier && identifier.Identifier.ValueText == parameter?.Identifier.ValueText ? count : 0;
			}
		}
	}

	// The names that the getter's binding context type may have. An untyped getter only gets a type from the type arguments or from a typed setter:
	// a source can't give it one, because it is a union, so such a call resolves to an obsolete signature, which is never intercepted.
	internal static IEnumerable<string> GetContextTypeNames(LambdaExpressionSyntax lambda, ArgumentSyntax argument)
	{
		if (lambda is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: TypeSyntax type }] })
		{
			return [GetSimpleName(type)];
		}

		if (argument.Parent is not ArgumentListSyntax { Arguments: var arguments, Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } })
		{
			return [];
		}

		var typeArguments = access.Name is GenericNameSyntax generic
			? generic.TypeArgumentList.Arguments.Select(static typeArgument => GetSimpleName(typeArgument))
			: [];
		var index = arguments.IndexOf(argument);

		return typeArguments.Concat(arguments
			.Where((other, otherIndex) => other.NameColon is NameColonSyntax name
				? name.Name.Identifier.ValueText is "setter" or "parameterSetter"
				: otherIndex == index + 1)
			.Select(static other => WithoutParentheses(other.Expression) is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: TypeSyntax setterContext }, _] }
				? GetSimpleName(setterContext)
				: null)
			.OfType<string>());
	}

	static string GetSimpleName(TypeSyntax type) => type switch
	{
		NullableTypeSyntax nullable => GetSimpleName(nullable.ElementType),
		QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
		AliasQualifiedNameSyntax aliasQualified => aliasQualified.Name.Identifier.ValueText,
		SimpleNameSyntax simple => simple.Identifier.ValueText,
		_ => ""
	};
}