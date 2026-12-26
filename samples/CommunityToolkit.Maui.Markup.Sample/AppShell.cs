using System.Diagnostics.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.Sample;

partial class AppShell : Shell
{
	static readonly ReadOnlyDictionary<Type, string> pageRouteMappingDictionary = new Dictionary<Type, string>(
	[
		// Tabs get their routes from their ShellContent, not from Routing.RegisterRoute
		new(typeof(NewsPage), $"//{nameof(NewsPage)}"),
		new(typeof(SettingsPage), $"//{nameof(SettingsPage)}"),
		CreateRoutePageMapping<NewsDetailPage, NewsDetailViewModel>(),
		CreateRoutePageMapping<AnyControlPage, AnyControlViewModel>(),
		CreateRoutePageMapping<LayoutsPage, LayoutsViewModel>(),
		CreateRoutePageMapping<PickersPage, PickersViewModel>(),
		CreateRoutePageMapping<SubmitStoryPage, SubmitStoryViewModel>()
	]).AsReadOnly();

	public AppShell()
	{
		this.FlyoutBehavior(FlyoutBehavior.Disabled)
			.Items(new TabBar()
				.Items(
					new ShellContent()
						.Title("News")
						.Icon(CreateTabIcon("\uf1ea"))
						.Route(nameof(NewsPage))
						.ContentTemplate<NewsPage>(),
					new ShellContent()
						.Title("Settings")
						.Icon(CreateTabIcon("\uf013"))
						.Route(nameof(SettingsPage))
						.ContentTemplate<SettingsPage>()));
	}

	public static string GetRoute<TPage, TViewModel>() where TPage : BaseContentPage<TViewModel>
														where TViewModel : BaseViewModel
	{
		return GetRoute(typeof(TPage));
	}

	public static string GetRoute(Type type)
	{
		if (!pageRouteMappingDictionary.TryGetValue(type, out var route))
		{
			throw new KeyNotFoundException($"No map for ${type} was found on navigation mappings. Please register your ViewModel in {nameof(AppShell)}.{nameof(pageRouteMappingDictionary)}");
		}

		return route;
	}

	static FontImageSource CreateTabIcon(string glyph) => new()
	{
		Glyph = glyph,
		FontFamily = "FontAwesome",
		Size = 22
	};

	static KeyValuePair<Type, string> CreateRoutePageMapping<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPage, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>() where TPage : BaseContentPage<TViewModel>
																					where TViewModel : BaseViewModel
	{
		var route = CreateRoute();
		Routing.RegisterRoute(route, typeof(TPage));

		return new KeyValuePair<Type, string>(typeof(TPage), route);

		static string CreateRoute()
		{
			if (typeof(TPage) == typeof(NewsDetailPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(NewsDetailPage)}";
			}

			if (typeof(TPage) == typeof(AnyControlPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(AnyControlPage)}";
			}

			if (typeof(TPage) == typeof(LayoutsPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(LayoutsPage)}";
			}

			if (typeof(TPage) == typeof(PickersPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(PickersPage)}";
			}

			if (typeof(TPage) == typeof(SubmitStoryPage))
			{
				return $"//{nameof(NewsPage)}/{nameof(SubmitStoryPage)}";
			}

			throw new NotSupportedException($"{typeof(TPage)} Not Implemented in {nameof(pageRouteMappingDictionary)}");
		}
	}
}