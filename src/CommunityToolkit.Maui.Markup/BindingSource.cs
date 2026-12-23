namespace CommunityToolkit.Maui.Markup;

/// <summary>The <c>source</c> of a typed binding: an object the getter reads from, or a <see cref="RelativeBindingSource"/> that finds it from the bound view.</summary>
/// <remarks>Pass either one directly, without naming this type: <c>source: viewModel</c>, or <c>source: Relative.AncestorBindingContext&lt;MyViewModel&gt;()</c>. An object of another type does not compile.</remarks>
/// <typeparam name="TBindingContext">The type of the getter's parameter.</typeparam>
public union BindingSource<TBindingContext>(TBindingContext?, RelativeBindingSource) where TBindingContext : class?;