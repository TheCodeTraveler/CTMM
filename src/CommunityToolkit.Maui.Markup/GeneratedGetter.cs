using System.ComponentModel;
using System.Linq.Expressions;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Lets the code that Markup's source generator adds to an app tell a typed binding what the compiler knows about its lambda, such as <c>static (MyViewModel vm) =&gt; vm.Address.Street</c>; app code never uses it.</summary>
/// <typeparam name="TBindingContext">The type the lambda reads from.</typeparam>
/// <typeparam name="TSource">The type the lambda returns.</typeparam>
/// <param name="getValue">Reads what the app's lambda reads, or <see langword="null"/> to let Markup create the delegate at run time.</param>
/// <param name="getNestedOwners">Reads the owner of each member after the first. Empty to let Markup create the delegates at run time.</param>
// Libraries built with Markup have calls to this type compiled in, so its public signatures can't change.
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class GeneratedGetter<TBindingContext, TSource>(
	Func<TBindingContext, TSource>? getValue = null,
	params Func<TBindingContext, object?>[] getNestedOwners)
{
	internal Func<TBindingContext, TSource>? GetValue { get; } = getValue;
	internal Func<TBindingContext, object?>[] GetNestedOwners { get; } = getNestedOwners;

	/// <summary>Whether the code that calls <c>BindTwoWay</c> can use the setter of the property that the lambda names, which Markup can't find out at run time.</summary>
	public bool IsSetterAccessible { get; init; }

	/// <summary>Creates the lambda to pass on instead of the one the app wrote.</summary>
	/// <typeparam name="TGetter">The delegate type of the lambda, always <c>Func&lt;TBindingContext, TSource&gt;</c>.</typeparam>
	/// <param name="getter">The lambda that the app wrote.</param>
	/// <returns>A lambda with the same body that also carries what this object knows about it.</returns>
	public Expression<TGetter> WrapGetter<TGetter>(Expression<TGetter> getter) where TGetter : Delegate
	{
		ArgumentNullException.ThrowIfNull(getter);

		return Expression.Lambda<TGetter>(new GeneratedGetterBody<TBindingContext, TSource>(getter.Body, this), getter.Parameters);
	}
}