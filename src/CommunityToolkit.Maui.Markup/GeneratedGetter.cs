using System.ComponentModel;
using System.Linq.Expressions;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Lets the code that Markup's source generator adds to an app tell a typed binding what the compiler knows about a <c>getter</c>; app code never uses it.</summary>
/// <typeparam name="TBindingContext">The type the getter reads from.</typeparam>
/// <typeparam name="TSource">The type the getter returns.</typeparam>
/// <param name="isSetterAccessible">Whether the code that wrote the getter can also write the member that it reads.</param>
/// <param name="getValue">Reads what the app's getter reads, or <see langword="null"/> to let Markup create the delegate at run time.</param>
/// <param name="getNestedOwners">Reads the owner of each member after the first. Empty to let Markup create the delegates at run time.</param>
// Libraries built with Markup have calls to this type compiled in, so its public signatures can't change.
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class GeneratedGetter<TBindingContext, TSource>(
	bool isSetterAccessible,
	Func<TBindingContext, TSource>? getValue = null,
	params Func<TBindingContext, object?>[] getNestedOwners)
{
	internal bool IsSetterAccessible { get; } = isSetterAccessible;
	internal Func<TBindingContext, TSource>? GetValue { get; } = getValue;
	internal Func<TBindingContext, object?>[] GetNestedOwners { get; } = getNestedOwners;

	/// <summary>Creates the getter to pass on instead of the one the app wrote.</summary>
	/// <typeparam name="TGetter">The delegate type of the getter, always <c>Func&lt;TBindingContext, TSource&gt;</c>.</typeparam>
	/// <param name="getter">The getter that the app wrote.</param>
	/// <returns>A getter with the same body that also carries what this object knows about it.</returns>
	public Expression<TGetter> WrapGetter<TGetter>(Expression<TGetter> getter) where TGetter : Delegate
	{
		ArgumentNullException.ThrowIfNull(getter);

		return Expression.Lambda<TGetter>(new GeneratedGetterBody<TBindingContext, TSource>(getter.Body, this), getter.Parameters);
	}
}