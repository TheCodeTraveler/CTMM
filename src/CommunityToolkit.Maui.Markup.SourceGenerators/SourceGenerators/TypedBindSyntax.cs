using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>What a typed bind must look like for the generator to resolve it. The analyzers compile this file too.</summary>
static class TypedBindSyntax
{
	// By prefix, so that the generator and the analyzer also take the methods that Markup adds later
	internal static bool IsBindMethodName(string name) => name.StartsWith("Bind", StringComparison.Ordinal);

	// Every other method writes only through a setter that the app passes to it
	internal static bool IsTwoWayCall(InvocationExpressionSyntax call) => GetMethodName(call) is { Identifier.ValueText: "BindTwoWay" };

	// Without a semantic model, and strict: Roslyn resolves every overload again for each call that passes, which costs a lot of build time
	internal static bool CouldBeTypedBind(SyntaxNode node) => node is InvocationExpressionSyntax call && CouldBeTypedBind(call, IsTwoWayCall(call));

	internal static bool CouldBeTypedBind(InvocationExpressionSyntax call, bool isTwoWay) => GetMethodName(call) is SimpleNameSyntax methodName
		&& IsBindMethodName(methodName.Identifier.ValueText)
		&& HasGetterThatGains(call, isTwoWay, static (lambda, typeName) => lambda.Ancestors().OfType<TypeDeclarationSyntax>().Any(declaration => declaration.Identifier.ValueText == typeName));

	// A getter that reads through another object always gains. One that reads a single member gains only when BindTwoWay writes that member
	// with a setter that Markup can't use at run time, and only a class around the call can have such a setter.
	internal static bool HasGetterThatGains(InvocationExpressionSyntax call, bool isTwoWay, Func<LambdaExpressionSyntax, string, bool> couldReadOwnSetter)
	{
		var arguments = call.ArgumentList.Arguments;

		return arguments.Any(argument => CouldBeGetter(argument, arguments, isTwoWay)
			&& WithoutParentheses(argument.Expression) is LambdaExpressionSyntax lambda
			&& CountMembersRead(lambda) switch
			{
				0 => false,
				1 => isTwoWay && GetContextTypeNames(lambda, argument).Any(typeName => couldReadOwnSetter(lambda, typeName)),
				_ => GetContextTypeNames(lambda, argument).Any()
			});
	}

	static SimpleNameSyntax? GetMethodName(InvocationExpressionSyntax call) => call.Expression switch
	{
		MemberAccessExpressionSyntax access => access.Name,
		MemberBindingExpressionSyntax conditionalAccess => conditionalAccess.Name,
		_ => null
	};

	// A converter such as date => date.Date.Year looks like a getter, and BindTwoWay takes its converters right after its lambda
	static bool CouldBeGetter(ArgumentSyntax argument, SeparatedSyntaxList<ArgumentSyntax> arguments, bool isTwoWay) => argument.NameColon?.Name.Identifier.ValueText is string parameterName
		? parameterName is "getter" or "parameterGetter" or "sourceProperty"
		: !isTwoWay || !arguments.TakeWhile(other => other != argument).Any(static other => WithoutParentheses(other.Expression) is LambdaExpressionSyntax);

	internal static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression)
	{
		while (expression is ParenthesizedExpressionSyntax parenthesized)
		{
			expression = parenthesized.Expression;
		}

		return expression;
	}

	static int CountMembersRead(LambdaExpressionSyntax lambda)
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
	static IEnumerable<string> GetContextTypeNames(LambdaExpressionSyntax lambda, ArgumentSyntax argument)
	{
		if (lambda is ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [{ Type: TypeSyntax type }] })
		{
			return [GetSimpleName(type)];
		}

		if (argument.Parent is not ArgumentListSyntax { Arguments: var arguments, Parent: InvocationExpressionSyntax call })
		{
			return [];
		}

		var typeArguments = GetMethodName(call) is GenericNameSyntax generic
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