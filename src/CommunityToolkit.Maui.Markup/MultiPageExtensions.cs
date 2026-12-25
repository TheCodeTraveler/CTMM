namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="MultiPage{T}"/>, such as <see cref="TabbedPage"/>.</summary>
public static partial class MultiPageExtensions
{
	/// <summary>Adds the pages to the end of <see cref="MultiPage{T}.Children"/>, in order, and skips every <see langword="null"/>.</summary>
	/// <remarks>
	/// Calling it again adds to the existing pages; it never replaces them. Inside a <see cref="TabbedPage"/> subclass, call it as <c>this.Children(...)</c>.
	/// </remarks>
	/// <typeparam name="TMultiPage">The type of the <paramref name="multiPage"/>.</typeparam>
	/// <param name="multiPage">The page that receives the pages.</param>
	/// <param name="children">The pages to add. A <see langword="null"/> entry is ignored, so a condition can be written inline: <c>isAdmin ? adminPage : null</c>. To add a list, spread it: <c>[.. items.Select(CreatePage)]</c>.</param>
	/// <returns>The same <paramref name="multiPage"/>.</returns>
	/// <exception cref="NotSupportedException"><see cref="MultiPage{T}.ItemsSource"/> is set, so it creates the pages.</exception>
	public static TMultiPage Children<TMultiPage>(this TMultiPage multiPage, params ReadOnlySpan<Page?> children)
#nullable disable annotations
		where TMultiPage : MultiPage<Page>
#nullable enable annotations
	{
		foreach (var child in children)
		{
			if (child is not null)
			{
				multiPage.Children.Add(child);
			}
		}

		return multiPage;
	}
}
