using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class TypedBindReader
{
	static readonly SymbolDisplayFormat typeFormat = SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
		SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

	public static TypedBindCallModel? Read(InvocationExpressionSyntax call, SemanticModel model, CancellationToken token)
	{
		if (!InterceptorSupport.IsEnabled(call.SyntaxTree.Options)
			|| !CanGain(call, model, token)
			|| model.GetSymbolInfo(call, token).Symbol is not IMethodSymbol symbol)
		{
			return null;
		}

		var method = (symbol.ReducedFrom ?? symbol).OriginalDefinition;
		if (!IsTypedBindMethod(method))
		{
			return null;
		}

		var parameters = ImmutableArray.CreateBuilder<InterceptorParameterModel>(method.Parameters.Length);
		var hasGetter = false;

		foreach (var parameter in method.Parameters)
		{
			GetterModel? getter = null;
			if (parameter.Type is INamedTypeSymbol { Name: "Expression", TypeArguments: [INamedTypeSymbol { Name: "Func", TypeArguments: [var contextType, var sourceType] }] }
				&& FindArgument(call, symbol, parameter.Name) is ExpressionSyntax argument
				&& TypedBindSyntax.WithoutParentheses(argument) is LambdaExpressionSyntax lambda)
			{
				// A getter that gains nothing is passed on unchanged
				getter = ReadGetter(lambda, contextType, sourceType, symbol, model, token);
				hasGetter |= getter is not null;
			}

			parameters.Add(new(parameter.Type.ToDisplayString(typeFormat), Escape(parameter.Name), getter));
		}

		if (!hasGetter || model.GetInterceptableLocation(call, token) is not InterceptableLocation location)
		{
			return null;
		}

		return new(call.SyntaxTree.FilePath, location.GetInterceptsLocationAttributeSyntax(), new(
			method.ReturnType.ToDisplayString(typeFormat),
			method.Name,
			$"<{string.Join(", ", method.TypeParameters.Select(static parameter => Escape(parameter.Name)))}>",
			string.Concat(method.TypeParameters.Select(static parameter => GetConstraintClause(parameter))),
			$"{method.ContainingType.ToDisplayString(typeFormat)}.{method.Name}",
			parameters.MoveToImmutable()));
	}

	// Decided from declarations alone, because resolving a call that gains nothing costs as much as resolving one that does
	internal static bool CanGain(InvocationExpressionSyntax call, SemanticModel model, CancellationToken token) =>
		call.ArgumentList.Arguments.Any(argument => TypedBindSyntax.WithoutParentheses(argument.Expression) is LambdaExpressionSyntax lambda
			&& TypedBindSyntax.CountMembersRead(lambda) switch
			{
				0 => false,
				1 => TypedBindSyntax.GetContextTypeNames(lambda, argument).Any(typeName => ReadsOwnSetter(lambda, argument, typeName, model, token)),
				_ => TypedBindSyntax.GetContextTypeNames(lambda, argument).Any()
			});

	// Whether the one member that the getter reads belongs to a class around the call and only the compiler knows that the call can write it
	static bool ReadsOwnSetter(LambdaExpressionSyntax lambda, ArgumentSyntax argument, string typeName, SemanticModel model, CancellationToken token)
	{
		var declarations = argument.Ancestors().OfType<TypeDeclarationSyntax>().ToList();
		var contextDeclaration = declarations.Find(declaration => declaration.Identifier.ValueText == typeName);

		if (contextDeclaration is null
			|| GetMemberName(lambda.ExpressionBody) is not string memberName
			|| model.GetDeclaredSymbol(declarations[0], token) is not INamedTypeSymbol callingType
			|| model.GetDeclaredSymbol(contextDeclaration, token) is not INamedTypeSymbol contextType)
		{
			return false;
		}

		for (var type = contextType; type is not null; type = type.BaseType)
		{
			// An override has no setter of its own unless it overrides it, so the declaration it overrides decides
			if (type.GetMembers(memberName).FirstOrDefault(static member => member is IFieldSymbol or IPropertySymbol { IsOverride: false }) is ISymbol member)
			{
				return SetterAccess.Find([(member, contextType)], callingType, model.Compilation) is SetterAccessibility.OnlyKnownToCompiler;
			}
		}

		return false;
	}

	static string? GetMemberName(ExpressionSyntax? body) => body switch
	{
		ParenthesizedExpressionSyntax parenthesized => GetMemberName(parenthesized.Expression),
		PostfixUnaryExpressionSyntax suppression => GetMemberName(suppression.Operand),
		CastExpressionSyntax cast => GetMemberName(cast.Expression),
		MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
		_ => null
	};

	// The obsolete signatures of earlier releases keep the run-time path, so that generated code never calls an obsolete method
	static bool IsTypedBindMethod(IMethodSymbol method) => method is { IsExtensionMethod: true, IsGenericMethod: true, DeclaredAccessibility: Accessibility.Public }
		&& method.ContainingAssembly?.Name is "CommunityToolkit.Maui.Markup"
		&& TypedBindSyntax.IsBindMethodName(method.Name)
		&& !method.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name is nameof(ObsoleteAttribute));

	static ExpressionSyntax? FindArgument(InvocationExpressionSyntax call, IMethodSymbol symbol, string parameterName)
	{
		var arguments = call.ArgumentList.Arguments;
		for (var index = 0; index < arguments.Count; index++)
		{
			var argumentName = arguments[index].NameColon?.Name.Identifier.ValueText ?? symbol.Parameters[index].Name;
			if (argumentName == parameterName)
			{
				return arguments[index].Expression;
			}
		}

		return null;
	}

	static GetterModel? ReadGetter(LambdaExpressionSyntax lambda, ITypeSymbol contextParameter, ITypeSymbol sourceParameter, IMethodSymbol symbol, SemanticModel model, CancellationToken token)
	{
		var compilation = model.Compilation;
		var enclosingSymbol = model.GetEnclosingSymbol(lambda.SpanStart, token);
		var callingType = enclosingSymbol as INamedTypeSymbol ?? enclosingSymbol?.ContainingType;

		if (callingType is null || ReadPath(lambda, model, token) is not { Count: > 0 } path)
		{
			return null;
		}

		var accessibility = SetterAccess.Find([.. path.Select(static step => (step.Member, step.OwnerType))], callingType, compilation);
		var isSetterAccessible = accessibility is not SetterAccessibility.Inaccessible;

		// Passed on with the method's own type parameters, so no type has to be named
		var setterOnly = accessibility is SetterAccessibility.OnlyKnownToCompiler
			? new GetterModel(contextParameter.ToDisplayString(typeFormat), sourceParameter.ToDisplayString(typeFormat), ImmutableArray<MemberReadModel>.Empty, IsSetterAccessible: true)
			: null;

		var contextType = Substitute(contextParameter);
		var sourceType = Substitute(sourceParameter);

		// The run-time path already reads a single member without compiling anything
		if (path.Count is 1
			|| !CanBeNamed(contextType, compilation)
			|| !CanBeNamed(sourceType, compilation)
			|| path.Any(step => step.CastType is not null && !CanBeNamed(step.CastType, compilation)))
		{
			return setterOnly;
		}

		var reads = ImmutableArray.CreateBuilder<MemberReadModel>(path.Count);
		foreach (var (member, ownerType, castType) in path)
		{
			if (ReadMember(member, ownerType, compilation) is not MemberReadModel read)
			{
				return setterOnly;
			}

			reads.Add(read with { CastType = castType?.ToDisplayString(typeFormat) });
		}

		return new(contextType.ToDisplayString(typeFormat), sourceType.ToDisplayString(typeFormat), reads.MoveToImmutable(), isSetterAccessible);

		ITypeSymbol Substitute(ITypeSymbol type) => type is ITypeParameterSymbol typeParameter
			? symbol.TypeArguments[typeParameter.Ordinal].WithNullableAnnotation(symbol.TypeArgumentNullableAnnotations[typeParameter.Ordinal])
			: type;
	}

	// The members from the lambda's own parameter to the value it returns, or null for any other body
	static List<(ISymbol Member, ITypeSymbol OwnerType, ITypeSymbol? CastType)>? ReadPath(LambdaExpressionSyntax lambda, SemanticModel model, CancellationToken token)
	{
		var path = new List<(ISymbol, ITypeSymbol, ITypeSymbol?)>();
		ITypeSymbol? castType = null;
		var body = lambda.ExpressionBody;

		while (true)
		{
			switch (body)
			{
				case ParenthesizedExpressionSyntax parenthesized:
					body = parenthesized.Expression;
					continue;
				case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppression:
					body = suppression.Operand;
					continue;
				// A cast belongs to the member that it wraps
				case CastExpressionSyntax cast when castType is null && model.GetTypeInfo(cast, token).Type is ITypeSymbol type:
					castType = type;
					body = cast.Expression;
					continue;
				case MemberAccessExpressionSyntax { RawKind: (int)SyntaxKind.SimpleMemberAccessExpression } access
					when model.GetSymbolInfo(access, token).Symbol is ISymbol { IsStatic: false } member and (IPropertySymbol or IFieldSymbol)
						&& model.GetTypeInfo(access.Expression, token).Type is ITypeSymbol ownerType:
					path.Add((member, ownerType, castType));
					castType = null;
					body = access.Expression;
					continue;
			}

			break;
		}

		if (castType is not null
			|| body is not IdentifierNameSyntax identifier
			|| model.GetSymbolInfo(identifier, token).Symbol is not IParameterSymbol { ContainingSymbol: IMethodSymbol lambdaSymbol }
			|| !SymbolEqualityComparer.Default.Equals(lambdaSymbol, model.GetSymbolInfo(lambda, token).Symbol))
		{
			return null;
		}

		path.Reverse();
		return path;
	}

	static MemberReadModel? ReadMember(ISymbol member, ITypeSymbol ownerType, Compilation compilation)
	{
		if (IsReportedWhereUsed(member))
		{
			return null;
		}

		var readSymbol = member is IPropertySymbol { GetMethod: IMethodSymbol getMethod } ? getMethod : member;
		if (compilation.IsSymbolAccessibleWithin(readSymbol, compilation.Assembly))
		{
			return new(Escape(member.Name), Accessor: null, TypeArguments: "", CastType: null);
		}

		// An accessor for a struct owner would need the owner by reference
		return ownerType.IsValueType ? null : ReadThroughAccessor(member, compilation);
	}

	// Declared on the original definition, because the runtime matches the accessor's signature with the definition's
	static MemberReadModel? ReadThroughAccessor(ISymbol member, Compilation compilation)
	{
		var declaringType = member.ContainingType;
		var definition = member.OriginalDefinition;

		if (!CanBeNamed(declaringType, compilation)
			|| declaringType.ContainingType is { IsGenericType: true }
			|| definition is IPropertySymbol { GetMethod: null } or IPropertySymbol { RefKind: not RefKind.None })
		{
			return null;
		}

		var memberType = definition is IPropertySymbol property ? property.Type : ((IFieldSymbol)definition).Type;
		var typeParameters = declaringType.OriginalDefinition.TypeParameters;

		if (!CanBeNamedInDefinition(memberType, compilation)
			|| !typeParameters.All(parameter => parameter.ConstraintTypes.All(type => CanBeNamedInDefinition(type, compilation))))
		{
			return null;
		}

		var accessor = new MemberAccessorModel(
			declaringType.Arity is 0 ? "" : $"<{string.Join(", ", typeParameters.Select(static parameter => Escape(parameter.Name)))}>",
			string.Concat(typeParameters.Select(static parameter => GetConstraintClause(parameter))),
			declaringType.OriginalDefinition.ToDisplayString(typeFormat),
			memberType.ToDisplayString(typeFormat),
			definition.MetadataName,
			definition is IFieldSymbol);

		var typeArguments = declaringType.Arity is 0 ? "" : $"<{string.Join(", ", declaringType.TypeArguments.Select(static argument => argument.ToDisplayString(typeFormat)))}>";

		return new(Escape(member.Name), accessor, typeArguments, CastType: null);
	}

	static string Escape(string name) => SyntaxFacts.GetKeywordKind(name) is SyntaxKind.None ? name : "@" + name;

	static bool CanBeNamed(ITypeSymbol type, Compilation compilation) => type switch
	{
		IErrorTypeSymbol or ITypeParameterSymbol => false,
		IArrayTypeSymbol array => CanBeNamed(array.ElementType, compilation),
		INamedTypeSymbol named => !named.IsAnonymousType
			&& !named.IsFileLocal
			&& !IsReportedWhereUsed(named)
			&& !IsBehindAnExternAlias(named, compilation)
			&& compilation.IsSymbolAccessibleWithin(named, compilation.Assembly)
			&& named.TypeArguments.All(argument => CanBeNamed(argument, compilation))
			&& (named.ContainingType is null || CanBeNamed(named.ContainingType, compilation)),
		_ => type.TypeKind is TypeKind.Dynamic
	};

	static bool CanBeNamedInDefinition(ITypeSymbol type, Compilation compilation) => type switch
	{
		ITypeParameterSymbol => true,
		IArrayTypeSymbol array => CanBeNamedInDefinition(array.ElementType, compilation),
		INamedTypeSymbol { IsGenericType: true } generic => compilation.IsSymbolAccessibleWithin(generic.OriginalDefinition, compilation.Assembly)
			&& !IsReportedWhereUsed(generic)
			&& generic.TypeArguments.All(argument => CanBeNamedInDefinition(argument, compilation)),
		_ => CanBeNamed(type, compilation)
	};

	// A diagnostic that the app turned off around its own line would still be reported in the generated file
	static bool IsReportedWhereUsed(ISymbol symbol) => symbol.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name switch
	{
		nameof(ObsoleteAttribute) => attribute.NamedArguments.Any(static argument => argument.Key is "DiagnosticId"),
		"ExperimentalAttribute" or "SupportedOSPlatformAttribute" or "UnsupportedOSPlatformAttribute" or "ObsoletedOSPlatformAttribute" => true,
		_ => false
	});

	static bool IsBehindAnExternAlias(INamedTypeSymbol type, Compilation compilation) =>
		compilation.GetMetadataReference(type.ContainingAssembly) is { Properties.Aliases: { IsDefaultOrEmpty: false } aliases } && !aliases.Contains("global");

	static string GetConstraintClause(ITypeParameterSymbol parameter)
	{
		var constraints = new List<string>();

		if (parameter.HasUnmanagedTypeConstraint)
		{
			constraints.Add("unmanaged");
		}
		else if (parameter.HasValueTypeConstraint)
		{
			constraints.Add("struct");
		}
		else if (parameter.HasReferenceTypeConstraint)
		{
			constraints.Add(parameter.ReferenceTypeConstraintNullableAnnotation is NullableAnnotation.Annotated ? "class?" : "class");
		}
		else if (parameter.HasNotNullConstraint)
		{
			constraints.Add("notnull");
		}

		constraints.AddRange(parameter.ConstraintTypes.Select(static type => type.ToDisplayString(typeFormat)));

		if (parameter.HasConstructorConstraint && !parameter.HasValueTypeConstraint)
		{
			constraints.Add("new()");
		}

		return constraints.Count is 0 ? "" : $" where {Escape(parameter.Name)} : {string.Join(", ", constraints)}";
	}
}