using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Methods that create Shell items. Add <c>using static CommunityToolkit.Maui.Markup.ShellItems;</c> to call them by name only.</summary>
public static partial class ShellItems
{
	/// <summary>Creates a <see cref="ShellContent"/> that creates a <typeparamref name="TPage"/> when it is shown first.</summary>
	/// <remarks>The app's services create the page, so its constructor can take registered services. The page itself doesn't have to be registered.</remarks>
	/// <typeparam name="TPage">The type of the page to create.</typeparam>
	/// <param name="title">The title in the tab bar and the flyout.</param>
	/// <param name="icon">The icon in the tab bar and the flyout.</param>
	/// <param name="route">The name that <see cref="Shell.GoToAsync(ShellNavigationState)"/> uses to open the page.</param>
	/// <returns>The new <see cref="ShellContent"/>.</returns>
	public static ShellContent ShellContentFor<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage>(string? title = null, ImageSource? icon = null, string? route = null) where TPage : Page
	{
		var shellContent = new ShellContent().ContentTemplate<TPage>();

		// An explicit null would win over a style's value
		if (title is not null)
		{
			shellContent.Title = title;
		}

		if (icon is not null)
		{
			shellContent.Icon = icon;
		}

		if (route is not null)
		{
			shellContent.Route = route;
		}

		return shellContent;
	}
}