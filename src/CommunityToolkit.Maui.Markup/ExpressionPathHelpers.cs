using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace CommunityToolkit.Maui.Markup;

static class ExpressionPathHelpers
{
	public static Func<TBindingContext, TSource> ConvertExpressionToFunc<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>> expression) where TBindingContext : class?
	{
		ArgumentNullException.ThrowIfNull(expression);

		var body = expression.Body;
		if (body is GeneratedGetterBody<TBindingContext, TSource> { GeneratedGetter: var generated, Body: var appBody })
		{
			if (generated.GetValue is not null)
			{
				return generated.GetValue;
			}

			body = appBody;
		}

		// Compiling is most of the cost of a binding.
		return body is MemberExpression { Expression: ParameterExpression, Member: PropertyInfo { GetMethod: MethodInfo getMethod } }
			&& getMethod.ReturnType == typeof(TSource)
				? getMethod.CreateDelegate<Func<TBindingContext, TSource>>()
				: expression.Compile();
	}

	public static (Func<TBindingContext, object?>, string)[] ValidateHandlers<TBindingContext>((Func<TBindingContext, object?>, string)[] handlers)
	{
		ArgumentNullException.ThrowIfNull(handlers);

		if (handlers.Length is 0)
		{
			throw new InvalidOperationException("Invalid handlers. The `handlers` parameter must include at least one member path segment.");
		}

		if (handlers.Any(static handler => string.IsNullOrWhiteSpace(handler.Item2)))
		{
			throw new InvalidOperationException("Invalid handlers. The `handlers` parameter cannot contain null/empty member names.");
		}

		if (handlers.Any(static handler => handler.Item1 is null))
		{
			throw new InvalidOperationException("Invalid handlers. Each handler must include the function that returns the object raising PropertyChanged for its member name.");
		}

		return handlers;
	}

	public static (Func<TBindingContext, object?>, string)[]? GetHandlersOrNull<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>>? expression)
	{
		if (expression is null)
		{
			return null;
		}

		var members = new Stack<MemberExpression>();
		var currentExpression = UnwrapConvertExpression(expression.Body);

		while (currentExpression is MemberExpression memberExpression)
		{
			members.Push(memberExpression);
			currentExpression = UnwrapConvertExpression(memberExpression.Expression);
		}

		return currentExpression switch
		{
			ParameterExpression parameterExpression when members.Count > 0 => CreateHandlers<TBindingContext>(parameterExpression, members, (expression.Body as GeneratedGetterBody<TBindingContext, TSource>)?.GeneratedGetter.GetNestedOwners ?? []),
			// A getter rooted in a captured variable or a static member doesn't read the binding context, so it has no handlers and no member to write back to.
			ConstantExpression when members.Count > 0 => null,
			null when members.Count > 0 => null,
			// An identity getter returns the binding context itself, which MAUI already watches, so it has no handlers either.
			ParameterExpression => null,
			_ => throw CreateInvalidGetterException()
		};
	}

	public static void ThrowIfIdentityGetterHasSetter<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>>? getter, Action<TBindingContext, TSource?>? setter)
	{
		if (setter is not null && getter is not null && IsIdentityGetter(getter))
		{
			throw new InvalidOperationException("Invalid getter. A `getter` that returns the binding context itself has no member to write back to. Remove the setter");
		}
	}

	public static bool IsIdentityGetter(LambdaExpression getter)
		=> UnwrapConvertExpression(getter.Body) is ParameterExpression;

	// An expression getter can't use ?., so without this check a null owner throws a NullReferenceException that MAUI catches on every apply.
	public static Func<TBindingContext, bool>? CreateHasEveryNestedOwner<TBindingContext, TSource>(Expression<Func<TBindingContext, TSource>> getter, (Func<TBindingContext, object?>, string)[]? handlers)
	{
		if (handlers is null)
		{
			return null;
		}

		// HasValue of a null Nullable<T> is false, so its owner may be null.
		var handlersWithRequiredOwner = IsNullableHasValue(getter.Body) ? handlers[..^1] : handlers;
		if (handlersWithRequiredOwner.Length < 2)
		{
			return null;
		}

		var nestedOwnerGetters = handlersWithRequiredOwner[1..].Select(static handler => handler.Item1).ToArray();
		return bindingContext =>
		{
			foreach (var getNestedOwner in nestedOwnerGetters)
			{
				if (getNestedOwner(bindingContext) is null)
				{
					return false;
				}
			}

			return true;
		};
	}

	// Only for a getter that reads a member, so not for an identity getter.
	// Writes through the members the getter's own expression names, so there is nothing to compile and nothing to look up by name.
	public static bool TryCreateSetter<TBindingContext, TSource>(
		Expression<Func<TBindingContext, TSource>> getter,
		(Func<TBindingContext, object?>, string)[]? handlers,
		[NotNullWhen(true)] out Action<TBindingContext, TSource?>? setter)
	{
		setter = null;

		var getterMember = GetGetterMember(getter);
		var isSetterAccessible = getter.Body is GeneratedGetterBody<TBindingContext, TSource> { GeneratedGetter.IsSetterAccessible: true };
		if (handlers is null)
		{
			return false;
		}

		var memberType = getterMember.Member is PropertyInfo property ? property.PropertyType : ((FieldInfo)getterMember.Member).FieldType;
		var canHoldEveryValue = memberType.IsAssignableFrom(typeof(TSource));
		if (!canHoldEveryValue && !IsWidening(memberType, typeof(TSource)))
		{
			return false;
		}

		var writes = new List<(Func<TBindingContext, object?> GetOwner, MemberInfo Member)>();
		for (var currentMember = getterMember; currentMember is not null; currentMember = UnwrapConvertExpression(currentMember.Expression) as MemberExpression)
		{
			if (!IsWritable(currentMember.Member, isSetterAccessible))
			{
				return false;
			}

			writes.Add((handlers[^(writes.Count + 1)].Item1, currentMember.Member));

			// A struct owner is a boxed copy, so the copy has to be written back into its own owner.
			if (UnwrapConvertExpression(currentMember.Expression)?.Type.IsValueType is not true)
			{
				break;
			}
		}

		setter = (bindingContext, value) =>
		{
			object? valueToWrite = value;

			// A widened getter, such as a Person read as SelectedItem's object, lets the control hold a value that the member can't.
			if (!canHoldEveryValue)
			{
				var (getLeafOwner, leafMember) = writes[0];

				// The binding compares values as TSource, so 2.0 and 2.4 differ there although an int member holds 2 for both.
				if (!TryNarrow(memberType, ref valueToWrite)
					|| (getLeafOwner(bindingContext) is object leafOwner && Equals(GetMemberValue(leafMember, leafOwner), valueToWrite)))
				{
					return;
				}
			}

			foreach (var (getOwner, member) in writes)
			{
				if (getOwner(bindingContext) is not object owner)
				{
					return;
				}

				SetMemberValue(member, owner, valueToWrite);
				valueToWrite = owner;
			}
		};

		return true;
	}

	// Only for a getter that reads a member, so not for an identity getter.
	public static MemberExpression GetGetterMember(LambdaExpression getter)
		=> (MemberExpression)UnwrapConvertExpression(getter.Body)!;

	public static InvalidOperationException CreateInvalidGetterException()
		=> new("Invalid getter. The `getter` parameter must point to a property path in the ViewModel and cannot add additional logic");

	static (Func<TBindingContext, object?>, string)[] CreateHandlers<TBindingContext>(ParameterExpression parameterExpression, Stack<MemberExpression> membersFromRoot, Func<TBindingContext, object?>[] getGeneratedNestedOwners)
	{
		var handlers = new (Func<TBindingContext, object?>, string)[membersFromRoot.Count];
		var index = 0;

		// The generator counts the members in the source text; C# adds one for a tuple's eighth element (Rest.Item1)
		var hasGeneratedOwners = getGeneratedNestedOwners.Length == membersFromRoot.Count - 1;

		foreach (var memberExpression in membersFromRoot)
		{
			var ownerExpression = UnwrapConvertExpression(memberExpression.Expression) ?? throw CreateInvalidGetterException();

			handlers[index] = ownerExpression == parameterExpression
				? (static bindingContext => bindingContext, memberExpression.Member.Name)
				: (hasGeneratedOwners ? getGeneratedNestedOwners[index - 1] : CompileOwnerGetter<TBindingContext>(ownerExpression, parameterExpression), memberExpression.Member.Name);
			index++;
		}

		return handlers;
	}

	// TypedBinding reads the owners in order and stops at the first null one,
	// so a nested owner getter only runs after every owner before it returned an object.
	static Func<TBindingContext, object?> CompileOwnerGetter<TBindingContext>(Expression ownerExpression, ParameterExpression parameterExpression)
		=> Expression.Lambda<Func<TBindingContext, object?>>(Expression.Convert(ownerExpression, typeof(object)), parameterExpression).Compile(preferInterpretation: true);

	static bool IsWidening(Type memberType, Type sourceType)
	{
		if (sourceType.IsAssignableFrom(memberType))
		{
			return true;
		}

		var memberValueType = Nullable.GetUnderlyingType(memberType);
		var sourceValueType = Nullable.GetUnderlyingType(sourceType);

		// An int? read as a double is not widening: the getter has no value to return for null.
		if (memberValueType is not null && sourceValueType is null)
		{
			return false;
		}

		return IsNumberWidening(memberValueType ?? memberType, sourceValueType ?? sourceType);
	}

	// C#'s implicit numeric conversions, plus decimal to float or double, which a double control such as a Stepper needs.
	static bool IsNumberWidening(Type from, Type to)
	{
		if (!IsNumber(from) || !IsNumber(to))
		{
			return false;
		}

		var fromCode = Type.GetTypeCode(from);
		return Type.GetTypeCode(to) switch
		{
			TypeCode.Int16 => fromCode is TypeCode.SByte or TypeCode.Byte,
			TypeCode.UInt16 => fromCode is TypeCode.Byte,
			TypeCode.Int32 => fromCode is >= TypeCode.SByte and <= TypeCode.UInt16,
			TypeCode.UInt32 => fromCode is TypeCode.Byte or TypeCode.UInt16,
			TypeCode.Int64 => fromCode is >= TypeCode.SByte and <= TypeCode.UInt32,
			TypeCode.UInt64 => fromCode is TypeCode.Byte or TypeCode.UInt16 or TypeCode.UInt32,
			TypeCode.Single => fromCode is >= TypeCode.SByte and <= TypeCode.UInt64 or TypeCode.Decimal,
			TypeCode.Double => fromCode is >= TypeCode.SByte and <= TypeCode.Single or TypeCode.Decimal,
			TypeCode.Decimal => fromCode is >= TypeCode.SByte and <= TypeCode.UInt64,
			_ => false
		};
	}

	static bool IsNumber(Type type) => !type.IsEnum && Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.Decimal;

	// Converts numbers as .NET MAUI does for a binding to the member itself, so 2.5 becomes 2 and 3.5 becomes 4 in an int.
	static bool TryNarrow(Type memberType, ref object? value)
	{
		var underlyingType = Nullable.GetUnderlyingType(memberType);
		if (value is null)
		{
			return !memberType.IsValueType || underlyingType is not null;
		}

		if (memberType.IsInstanceOfType(value))
		{
			return true;
		}

		var valueType = underlyingType ?? memberType;
		if (!IsNumber(value.GetType()) || !IsNumber(valueType))
		{
			return false;
		}

		try
		{
			value = Convert.ChangeType(value, valueType, CultureInfo.InvariantCulture);
			return true;
		}
		catch (OverflowException)
		{
			return false;
		}
	}

	static bool IsWritable(MemberInfo member, bool isSetterAccessible) => member switch
	{
		// Only Markup's source generator knows the caller. Without it, a setter no less accessible than the getter is assumed usable,
		// so `{ get; private set; }` bound inside its own class is only read there, although C# lets that class write it.
		PropertyInfo { GetMethod: MethodInfo getMethod, SetMethod: MethodInfo setMethod } => (isSetterAccessible || setMethod.IsPublic || setMethod.IsAssembly || setMethod.IsFamilyOrAssembly || IsNoLessAccessible(setMethod, getMethod))
			&& !IsInitOnly(setMethod),
		FieldInfo field => !field.IsInitOnly,
		_ => false
	};

	// A project below .NET 5 declares its own IsExternalInit, so the type itself wouldn't match.
	static bool IsInitOnly(MethodInfo setMethod)
		=> setMethod.ReturnParameter.GetRequiredCustomModifiers().Any(static modifier => modifier.FullName == typeof(IsExternalInit).FullName);

	static bool IsNoLessAccessible(MethodInfo setMethod, MethodInfo getMethod)
	{
		var setterAccess = setMethod.Attributes & MethodAttributes.MemberAccessMask;
		var getterAccess = getMethod.Attributes & MethodAttributes.MemberAccessMask;

		return setterAccess == getterAccess
			|| getterAccess is MethodAttributes.Private
			|| (getterAccess is MethodAttributes.FamANDAssem && setterAccess is MethodAttributes.Family);
	}

	static object? GetMemberValue(MemberInfo member, object owner)
		=> member is PropertyInfo property
			? property.GetValue(owner, BindingFlags.DoNotWrapExceptions, null, null, null)
			: ((FieldInfo)member).GetValue(owner);

	static void SetMemberValue(MemberInfo member, object owner, object? value)
	{
		if (member is PropertyInfo property)
		{
			// The setter's own exception reaches MAUI's log, as it does from a setter that is passed in.
			property.SetValue(owner, value, BindingFlags.DoNotWrapExceptions, null, null, null);
		}
		else
		{
			((FieldInfo)member).SetValue(owner, value);
		}
	}

	public static string GetDisplayName(MemberExpression memberExpression)
	{
		var member = memberExpression.Member;

		// Nullable<T>.Value alone doesn't say which member of the view model is meant.
		if (member.DeclaringType is Type declaringType
			&& Nullable.GetUnderlyingType(declaringType) is not null
			&& UnwrapConvertExpression(memberExpression.Expression) is MemberExpression nullableMember)
		{
			return $"{GetDisplayName(nullableMember)}.{member.Name}";
		}

		// A generic type's name ends in a backtick and its arity, which breaks the quoting in the message.
		return $"{member.DeclaringType?.Name.Split('`')[0]}.{member.Name}";
	}

	static bool IsNullableHasValue(Expression getterBody)
		=> UnwrapConvertExpression(getterBody) is MemberExpression { Member.Name: nameof(Nullable<int>.HasValue), Expression: Expression owner }
			&& Nullable.GetUnderlyingType(owner.Type) is not null;

	static Expression? UnwrapConvertExpression(Expression? expression)
	{
		if (expression is GeneratedGetterBody generatedBody)
		{
			expression = generatedBody.Body;
		}

		while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } unaryExpression)
		{
			expression = unaryExpression.Operand;
		}

		return expression;
	}
}