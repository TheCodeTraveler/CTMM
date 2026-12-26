namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for the routes of <see cref="Routing"/>.</summary>
public static partial class RoutingExtensions
{
	/// <summary>Sets the route of a <see cref="Shell"/> item: the name that <see cref="Shell.GoToAsync(ShellNavigationState)"/> uses to open it.</summary>
	/// <remarks>
	/// Set it on the <see cref="ShellContent"/>, <see cref="Tab"/>, <see cref="FlyoutItem"/> or <see cref="TabBar"/>, not on the page inside: <see cref="Shell"/> doesn't use that page's route.
	/// A page that isn't in the <see cref="Shell"/> gets its route from <c>RegisterRoute</c>.
	/// </remarks>
	/// <typeparam name="TElement">The type of the <paramref name="element"/>.</typeparam>
	/// <param name="element">The Shell item to change.</param>
	/// <param name="route">The name, without a <c>/</c>. Upper and lower case differ. Items with the same parent need different names.</param>
	/// <returns>The same <paramref name="element"/>.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="route"/> is <see langword="null"/>.</exception>
	public static TElement Route<TElement>(this TElement element, string route) where TElement : Element
	{
		// .NET MAUI accepts null and throws NullReferenceException later, when the item is added
		ArgumentNullException.ThrowIfNull(route);

		if (element is BaseShellItem item)
		{
			// Routing.SetRoute skips the check for a second item with the same route
			item.Route = route;
		}
		else
		{
			Routing.SetRoute(element, route);
		}

		return element;
	}
}