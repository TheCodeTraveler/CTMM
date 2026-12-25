namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="ShellItem"/>, such as <see cref="FlyoutItem"/> and <see cref="TabBar"/>.</summary>
public static partial class ShellItemExtensions
{
	/// <summary>Adds the tabs to the end of <see cref="ShellItem.Items"/>, in order.</summary>
	/// <remarks>
	/// Calling it again adds to the existing tabs; it never replaces them.
	/// A <see cref="ShellContent"/> gives its tab its title, icon and badge. A <see cref="Tab"/> has its own.
	/// </remarks>
	/// <typeparam name="TShellItem">The type of the <paramref name="shellItem"/>.</typeparam>
	/// <param name="shellItem">The <see cref="ShellItem"/> that receives the tabs.</param>
	/// <param name="items">The tabs to add: a <see cref="Tab"/>, a <see cref="ShellContent"/> or a <see cref="ContentPage"/>. Don't pass <see langword="null"/> for a tab that only some users get: always add it, and call <c>.IsVisible(isAdmin)</c> on it. To add a list, spread it: <c>[.. items.Select(CreateTab)]</c>.</param>
	/// <returns>The same <paramref name="shellItem"/>.</returns>
	/// <exception cref="NullReferenceException">An entry is a <see langword="null"/> <see cref="ShellContent"/> or page: .NET MAUI can't convert it to a <see cref="ShellSection"/>. To show a tab only to some users, always add it, and call <c>.IsVisible(isAdmin)</c> on the <see cref="Tab"/> or <see cref="ShellContent"/> itself. A <see langword="null"/> <see cref="Tab"/> is ignored.</exception>
	public static TShellItem Items<TShellItem>(this TShellItem shellItem, params ReadOnlySpan<ShellSection?> items) where TShellItem : ShellItem
	{
		foreach (var item in items)
		{
			if (item is not null)
			{
				shellItem.Items.Add(item);
			}
		}

		return shellItem;
	}

	/// <summary>Sets <see cref="ShellItem.CurrentItem"/>: the tab that is shown.</summary>
	/// <typeparam name="TShellItem">The type of the <paramref name="shellItem"/>.</typeparam>
	/// <param name="shellItem">The <see cref="ShellItem"/> to change.</param>
	/// <param name="currentItem">The tab to show. Add it with <c>Items</c> too: <see cref="Shell"/> can't show a tab that isn't in <see cref="ShellItem.Items"/>.</param>
	/// <returns>The same <paramref name="shellItem"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="currentItem"/> is <see langword="null"/>.</exception>
	public static TShellItem CurrentItem<TShellItem>(this TShellItem shellItem, ShellSection currentItem) where TShellItem : ShellItem
	{
		// With null, .NET MAUI shows no page, and iOS throws InvalidOperationException
		ArgumentNullException.ThrowIfNull(currentItem);
		shellItem.CurrentItem = currentItem;
		return shellItem;
	}
}