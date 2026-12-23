using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

enum WriteBackProblem
{
	ItemItselfWithSetter,
	ItemItselfWithMode,
	ItemItselfOnTwoWayProperty,
	UnwritableGetter,
	SetterNotGenerated,
	SetterOutOfReach,
	GetterConvertsMember,
	MissingSetter,
	MissingSetterAndConvertBack,
	MissingConvertBack,
	MissingConvertBackAndMaybeSetter,
	UnwritableGetterAndMissingConvertBack
}

/// <summary>A binding that can't write back although it is asked to, or that throws because of it.</summary>
/// <param name="DoesNothing">A OneWayToSource binding that can't write does nothing, instead of only showing the value.</param>
/// <param name="CanUseOneWay">Whether the target property can be bound OneWay, which a read-only property can't.</param>
/// <param name="DoesControlKeepEditedValue">Whether a OneWay binding stops showing the source's next value after an edit.</param>
/// <param name="PassSetterLambda">The setter that the calling code could pass, when it can write what the getter reads.</param>
/// <param name="CanTakeSetter">False for a parameter getter without the handlers that a parameterSetter needs.</param>
/// <param name="DoesGetterReadFromItem">False for a captured or static getter, which no setter can be passed for.</param>
/// <param name="MemberName">The member that the getter returns, when it returns one.</param>
sealed record UnwritableBinding(
	WriteBackProblem Problem,
	string GetterParameterName,
	string SetterParameterName,
	string ModeParameterName,
	ArgumentSyntax Getter,
	bool WritesBack,
	bool DoesNothing,
	bool CanUseOneWay,
	bool DoesControlKeepEditedValue,
	string? PassSetterLambda,
	bool CanTakeSetter,
	bool DoesGetterReadFromItem,
	string? MemberName);

/// <summary>Finds the bindings of a typed Bind, BindCommand or gesture call that can't write back, as Markup decides it at run time.</summary>
static class TypedBindingWriteBack
{
	const int defaultMode = 0;
	const int twoWayMode = 1;
	const int oneWayToSourceMode = 3;

	public static IReadOnlyList<UnwritableBinding> Find(InvocationExpressionSyntax invocation, SemanticModel semanticModel, MarkupSymbols symbols, AppDefaultPropertyRegistrations registrations, TypedBindGeneratorInput generatorInput, CancellationToken cancellationToken)
	{
		if (invocation.Expression is not (MemberAccessExpressionSyntax or SimpleNameSyntax or MemberBindingExpressionSyntax)
			|| semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method
			|| !TypedBindingCall.IsTypedBindingMethod(method, symbols))
		{
			return [];
		}

		var call = new Call(invocation, method, semanticModel, symbols, registrations, generatorInput, cancellationToken);
		var isGesture = method.Name is "BindTapGesture" or "BindSwipeGesture";
		var found = new List<UnwritableBinding>();

		if (method.Name is "Bind")
		{
			Add(found, Check(call, "getter", "setter", "mode", isGestureCommand: false));
		}
		else
		{
			var commandModeName = method.Parameters.Any(static parameter => parameter.Name is "commandBindingMode") ? "commandBindingMode" : "mode";
			Add(found, Check(call, "getter", "setter", commandModeName, isGesture));
			Add(found, Check(call, "parameterGetter", "parameterSetter", "parameterBindingMode", isGestureCommand: false));
		}

		return found;

		static void Add(List<UnwritableBinding> bindings, UnwritableBinding? binding)
		{
			if (binding is not null)
			{
				bindings.Add(binding);
			}
		}
	}

	static UnwritableBinding? Check(in Call call, string getterName, string setterName, string modeName, bool isGestureCommand)
	{
		var getterParameter = call.Method.Parameters.FirstOrDefault(parameter => string.Equals(parameter.Name, getterName, StringComparison.Ordinal));
		if (getterParameter is null
			|| call.FindArgument(getterName) is not ArgumentSyntax getter
			|| TypedBindingCall.IsNullOrDefaultLiteral(getter.Expression))
		{
			return null;
		}

		// The handlers overloads take a Func getter, so Markup has no expression to create a setter from.
		var hasHandlers = getterParameter.Type.Name is not "Expression";
		var lambda = getter.Expression as LambdaExpressionSyntax ?? (hasHandlers ? null : call.FindLocalGetter(getter.Expression));
		if (lambda is null)
		{
			return null;
		}

		var path = GetterPath.Create(lambda, call.SemanticModel, call.CancellationToken);
		var hasSetter = call.HasArgument(setterName);
		var mode = call.GetMode(modeName);
		var (targetDefault, canUseOneWay, doesControlKeepEditedValue) = call.GetTarget(modeName);
		var isExplicitWriteBack = mode is twoWayMode or oneWayToSourceMode;
		var writesBack = isExplicitWriteBack || (mode is defaultMode && targetDefault is not null);
		var doesNothing = mode is oneWayToSourceMode || (mode is defaultMode && targetDefault is oneWayToSourceMode);

		// A getter in a variable is only reported for the setter that a lambda in the call would have written
		var isLocalGetter = getter.Expression != lambda;
		if (isLocalGetter && (hasSetter || path is not { StartsAtItem: true, IsItemItself: false }))
		{
			return null;
		}

		// Markup throws for a parameterSetter without parameterHandlers.
		var canTakeSetter = !hasHandlers || getterName is "getter" || call.HasArgument("parameterHandlers");

		UnwritableBinding Create(WriteBackProblem problem, string? passSetterLambda = null) => new(
			problem,
			getterName,
			setterName,
			modeName,
			getter,
			writesBack,
			doesNothing,
			canUseOneWay,
			doesControlKeepEditedValue,
			passSetterLambda,
			canTakeSetter,
			hasHandlers || path is not { StartsAtItem: false },
			path?.GetMemberName());

		if (!hasHandlers)
		{
			if (path is null || (isGestureCommand && path.IsItemItself))
			{
				return null;
			}

			if (path.IsItemItself)
			{
				if (hasSetter)
				{
					return Create(WriteBackProblem.ItemItselfWithSetter);
				}

				if (isExplicitWriteBack)
				{
					return canUseOneWay ? Create(WriteBackProblem.ItemItselfWithMode) : null;
				}

				return writesBack && canUseOneWay ? Create(WriteBackProblem.ItemItselfOnTwoWayProperty) : null;
			}

			// Markup throws for these, whatever the binding's mode: a gesture's command, and a setter, need a path from the item.
			if (!path.StartsAtItem && (hasSetter || isGestureCommand))
			{
				return null;
			}
		}

		if (!writesBack)
		{
			return null;
		}

		// A convert that may be null at run time leaves Markup without a converter, so only one written here is certain to need a convertBack.
		var isMissingConvertBack = getterName is "getter"
			&& call.FindArgument("convert") is ArgumentSyntax convert
			&& call.IsFunction(convert.Expression)
			&& !call.HasArgument("convertBack");

		if (hasSetter)
		{
			return isMissingConvertBack && canUseOneWay ? Create(WriteBackProblem.MissingConvertBack) : null;
		}

		var passSetterLambda = path is { StartsAtItem: true } && !isMissingConvertBack && canTakeSetter
			? path.CreateSetterLambda(call.Invocation, call.GetSourceType(getterName))
			: null;

		if (hasHandlers)
		{
			if (isMissingConvertBack)
			{
				return canUseOneWay ? Create(WriteBackProblem.MissingSetterAndConvertBack) : null;
			}

			return passSetterLambda is not null || canUseOneWay ? Create(WriteBackProblem.MissingSetter, passSetterLambda) : null;
		}

		var getterProblem = FindGetterProblem(path!, call.GetSourceType(getterName), call.SemanticModel.Compilation);

		// The calling class can use the setter, which Markup only learns from the code that its source generator writes for a call.
		if (getterProblem is WriteBackProblem.UnwritableGetter or WriteBackProblem.SetterOutOfReach && path!.StartsAtItem && path.CanCallingCodeWrite(call.Invocation))
		{
			getterProblem = call.GeneratorInput.WritesBack(call.Invocation, getterName, call.CancellationToken)
				? FindConversionProblem(path, call.GetSourceType(getterName), call.SemanticModel.Compilation)
				: WriteBackProblem.SetterNotGenerated;
		}

		if (isLocalGetter && getterProblem is not WriteBackProblem.SetterNotGenerated)
		{
			return null;
		}

		if (getterProblem is not WriteBackProblem problem)
		{
			return isMissingConvertBack && canUseOneWay ? Create(WriteBackProblem.MissingConvertBack) : null;
		}

		if (isMissingConvertBack)
		{
			return canUseOneWay ? Create(problem is WriteBackProblem.SetterOutOfReach ? WriteBackProblem.MissingConvertBackAndMaybeSetter : WriteBackProblem.UnwritableGetterAndMissingConvertBack) : null;
		}

		return passSetterLambda is not null || canUseOneWay ? Create(problem, passSetterLambda) : null;
	}

	/// <summary>Finds why Markup creates no setter for the getter at run time, or null when it creates one. Mirrors ExpressionPathHelpers.TryCreateSetter.</summary>
	static WriteBackProblem? FindGetterProblem(GetterPath path, ITypeSymbol? sourceType, Compilation compilation)
	{
		if (!path.StartsAtItem)
		{
			return WriteBackProblem.UnwritableGetter;
		}

		foreach (var member in path.Members)
		{
			if (FindMemberProblem(member.Symbol, compilation) is WriteBackProblem problem)
			{
				return problem;
			}

			// A struct owner is a copy, which Markup writes back into its own owner.
			if (member.OwnerType?.IsValueType is not true)
			{
				break;
			}
		}

		return FindConversionProblem(path, sourceType, compilation);
	}

	static WriteBackProblem? FindConversionProblem(GetterPath path, ITypeSymbol? sourceType, Compilation compilation)
		=> sourceType is null
			|| path.Members[0].Type is not ITypeSymbol memberType
			|| CanAssign(sourceType, memberType, compilation)
			|| IsWidening(memberType, sourceType, compilation)
				? null
				: WriteBackProblem.GetterConvertsMember;

	static WriteBackProblem? FindMemberProblem(ISymbol member, Compilation compilation)
	{
		if (member is IFieldSymbol field)
		{
			return field.IsReadOnly || field.IsConst ? WriteBackProblem.UnwritableGetter : null;
		}

		var property = (IPropertySymbol)member;
		while (property.OverriddenProperty is IPropertySymbol overridden)
		{
			property = overridden;
		}

		if (property.SetMethod is { IsInitOnly: true })
		{
			return WriteBackProblem.UnwritableGetter;
		}

		// Markup also writes another project's internal setter. The editor shows it to the analyzer and the build doesn't, so it counts as unseen in both.
		if (property.SetMethod is IMethodSymbol setter
			&& HasRunTimeAccess(setter, property.GetMethod)
			&& (setter.DeclaredAccessibility is not Accessibility.Internal || compilation.IsSymbolAccessibleWithin(setter, compilation.Assembly)))
		{
			return null;
		}

		// System's value types, such as DateTime and Nullable<T>, have no internal setters that a reference assembly could hide.
		return SymbolEqualityComparer.Default.Equals(property.ContainingAssembly, compilation.Assembly)
			|| (property.ContainingType.IsValueType && property.ContainingNamespace.ToDisplayString() is "System")
				? WriteBackProblem.UnwritableGetter
				: WriteBackProblem.SetterOutOfReach;
	}

	static bool HasRunTimeAccess(IMethodSymbol setter, IMethodSymbol? getter)
		=> setter.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal
			|| setter.DeclaredAccessibility == getter?.DeclaredAccessibility
			|| getter?.DeclaredAccessibility is Accessibility.Private
			|| (getter?.DeclaredAccessibility is Accessibility.ProtectedAndInternal && setter.DeclaredAccessibility is Accessibility.Protected);

	static bool CanAssign(ITypeSymbol from, ITypeSymbol to, Compilation compilation)
	{
		if (to.OriginalDefinition.SpecialType is SpecialType.System_Nullable_T && to is INamedTypeSymbol { TypeArguments: [ITypeSymbol valueType] }
			&& SymbolEqualityComparer.Default.Equals(valueType, from))
		{
			return true;
		}

		var conversion = compilation.ClassifyCommonConversion(from, to);
		return conversion.IsIdentity
			|| (conversion.IsImplicit && !conversion.IsNumeric && !conversion.IsUserDefined && !conversion.IsNullable && (from.IsReferenceType || to.IsReferenceType));
	}

	static bool IsWidening(ITypeSymbol memberType, ITypeSymbol sourceType, Compilation compilation)
	{
		if (CanAssign(memberType, sourceType, compilation))
		{
			return true;
		}

		var memberValueType = GetNullableValueType(memberType);
		var sourceValueType = GetNullableValueType(sourceType);

		return (memberValueType is null || sourceValueType is not null)
			&& IsNumberWidening((memberValueType ?? memberType).SpecialType, (sourceValueType ?? sourceType).SpecialType);

		static ITypeSymbol? GetNullableValueType(ITypeSymbol type)
			=> type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [ITypeSymbol valueType] } ? valueType : null;
	}

	static bool IsNumberWidening(SpecialType from, SpecialType to)
	{
		if (!IsNumber(from) || !IsNumber(to))
		{
			return false;
		}

		return to switch
		{
			SpecialType.System_Int16 => from is SpecialType.System_SByte or SpecialType.System_Byte,
			SpecialType.System_UInt16 => from is SpecialType.System_Byte,
			SpecialType.System_Int32 => from is SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16,
			SpecialType.System_UInt32 => from is SpecialType.System_Byte or SpecialType.System_UInt16,
			SpecialType.System_Int64 => from is >= SpecialType.System_SByte and <= SpecialType.System_UInt32,
			SpecialType.System_UInt64 => from is SpecialType.System_Byte or SpecialType.System_UInt16 or SpecialType.System_UInt32,
			SpecialType.System_Single => from is >= SpecialType.System_SByte and <= SpecialType.System_Decimal,
			SpecialType.System_Double => from is >= SpecialType.System_SByte and <= SpecialType.System_Single,
			SpecialType.System_Decimal => from is >= SpecialType.System_SByte and <= SpecialType.System_UInt64,
			_ => false
		};

		static bool IsNumber(SpecialType type) => type is >= SpecialType.System_SByte and <= SpecialType.System_Double;
	}

	readonly record struct Call(
		InvocationExpressionSyntax Invocation,
		IMethodSymbol Method,
		SemanticModel SemanticModel,
		MarkupSymbols Symbols,
		AppDefaultPropertyRegistrations Registrations,
		TypedBindGeneratorInput GeneratorInput,
		CancellationToken CancellationToken)
	{
		/// <summary>Gets the lambda that a local getter variable was declared with, when no code assigns the variable again.</summary>
		public LambdaExpressionSyntax? FindLocalGetter(ExpressionSyntax expression)
		{
			if (SemanticModel.GetSymbolInfo(expression, CancellationToken).Symbol is not ILocalSymbol { DeclaringSyntaxReferences: [SyntaxReference reference] } local
				|| reference.GetSyntax(CancellationToken) is not VariableDeclaratorSyntax { Initializer.Value: LambdaExpressionSyntax lambda } declarator
				|| declarator.FirstAncestorOrSelf<MemberDeclarationSyntax>() is not MemberDeclarationSyntax member)
			{
				return null;
			}

			var semanticModel = SemanticModel;
			var isReassigned = member.DescendantNodes().OfType<AssignmentExpressionSyntax>()
				.Any(assignment => SymbolEqualityComparer.Default.Equals(semanticModel.GetSymbolInfo(assignment.Left).Symbol, local));

			return isReassigned ? null : lambda;
		}

		public ArgumentSyntax? FindArgument(string parameterName) => TypedBindingCall.FindArgument(Invocation, Method, parameterName);

		public bool HasArgument(string parameterName)
			=> FindArgument(parameterName) is ArgumentSyntax argument && !TypedBindingCall.IsNullOrDefaultLiteral(argument.Expression);

		public int? GetMode(string parameterName)
		{
			if (!HasArgument(parameterName))
			{
				return defaultMode;
			}

			return SemanticModel.GetConstantValue(FindArgument(parameterName)!.Expression, CancellationToken) is { HasValue: true, Value: int mode }
				? mode
				: null;
		}

		public ITypeSymbol? GetSourceType(string getterName)
		{
			var getterType = (INamedTypeSymbol)Method.Parameters.First(parameter => string.Equals(parameter.Name, getterName, StringComparison.Ordinal)).Type;
			var function = getterType.Name is "Expression" ? getterType.TypeArguments[0] as INamedTypeSymbol : getterType;

			return function?.TypeArguments.LastOrDefault();
		}

		public bool IsFunction(ExpressionSyntax expression)
			=> expression is LambdaExpressionSyntax or AnonymousMethodExpressionSyntax
				|| SemanticModel.GetSymbolInfo(expression, CancellationToken) is { Symbol: IMethodSymbol } or { CandidateSymbols: [IMethodSymbol, ..] };

		/// <summary>
		/// Gets the two-way or one-way-to-source mode the target property has by default, when it is certain, and whether the property can be bound OneWay.
		/// Command properties of BindCommand and the gestures are one-way, unless an app registers others, which only a run-time warning covers.
		/// </summary>
		public (int? DefaultWriteBackMode, bool CanUseOneWay, bool DoesControlKeepEditedValue) GetTarget(string modeName)
		{
			if (modeName is not "mode" || Method.Name is not "Bind")
			{
				return (null, true, false);
			}

			if (FindArgument("targetProperty") is not ArgumentSyntax targetArgument)
			{
				return (HasTwoWayDefaultProperty() ? twoWayMode : null, true, IsBindableSliderOrStepper());
			}

			if (SemanticModel.GetSymbolInfo(targetArgument.Expression, CancellationToken).Symbol is not IFieldSymbol { IsStatic: true } field)
			{
				return (null, true, false);
			}

			var assemblyName = field.ContainingAssembly.Name;
			if (assemblyName is not "Microsoft.Maui" && !assemblyName.StartsWith("Microsoft.Maui.", StringComparison.Ordinal))
			{
				return (null, true, false);
			}

			var key = $"{field.ContainingType.ToDisplayString()}.{field.Name}";
			var propertyName = field.Name.EndsWith("Property", StringComparison.Ordinal) ? field.Name.Substring(0, field.Name.Length - "Property".Length) : field.Name;
			var property = field.ContainingType.GetMembers(propertyName).OfType<IPropertySymbol>().FirstOrDefault();
			var canUseOneWay = property is null || property.SetMethod is { DeclaredAccessibility: Accessibility.Public };

			// MAUI sets these properties itself in a way that overrides a OneWay binding for good.
			var doesControlKeepEditedValue = key is "Microsoft.Maui.Controls.DatePicker.IsOpenProperty"
				or "Microsoft.Maui.Controls.Picker.IsOpenProperty"
				or "Microsoft.Maui.Controls.TimePicker.IsOpenProperty"
				or "Microsoft.Maui.Controls.SearchHandler.QueryProperty"
				or "Microsoft.Maui.Controls.Slider.ValueProperty"
				or "Microsoft.Maui.Controls.Stepper.ValueProperty"
				or "Microsoft.Maui.Controls.SelectableItemsView.SelectedItemProperty"
				or "Microsoft.Maui.Controls.RadioButtonGroup.SelectedValueProperty";

			if (MauiDefaultBindingModes.TwoWayFields.Contains(key))
			{
				return (twoWayMode, canUseOneWay, doesControlKeepEditedValue);
			}

			// A property that only MAUI can set, such as VisualElement.Width, is OneWayToSource by default.
			return (!canUseOneWay || MauiDefaultBindingModes.OneWayToSourceFields.Contains(key) ? oneWayToSourceMode : null, canUseOneWay, doesControlKeepEditedValue);
		}

		INamedTypeSymbol? GetBindableType()
		{
			var index = -1;
			var typeParameters = Method.OriginalDefinition.TypeParameters;
			for (var position = 0; position < typeParameters.Length; position++)
			{
				if (typeParameters[position].Name is "TBindable")
				{
					index = position;
				}
			}

			return index < 0 ? null : Method.TypeArguments[index] as INamedTypeSymbol;
		}

		bool IsBindableSliderOrStepper()
		{
			for (var type = GetBindableType(); type is not null; type = type.BaseType)
			{
				if (type.ToDisplayString() is "Microsoft.Maui.Controls.Slider" or "Microsoft.Maui.Controls.Stepper")
				{
					return true;
				}
			}

			return false;
		}

		bool HasTwoWayDefaultProperty()
		{
			for (var type = GetBindableType(); type is not null; type = type.BaseType)
			{
				if (Registrations.MayRegister(type))
				{
					return false;
				}

				if (MauiDefaultBindingModes.TwoWayDefaultProperties.ContainsKey(type.ToDisplayString()))
				{
					return true;
				}
			}

			return false;
		}
	}
}