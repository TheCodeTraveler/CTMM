using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class BaseShellItemExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public void IsVisible_False_HidesTheTab()
	{
		// Act
		var tabBar = new TabBar().Items(CreateContent("news"), CreateContent("admin").IsVisible(false));

		// Assert
		Assert.That(((IShellItemController)tabBar).GetItems().Select(static section => section.Title), Is.EqualTo(new[] { "news" }));
	}

	[Test]
	public async Task FlyoutItemIsVisible_False_HidesTheItemOnlyFromTheFlyout()
	{
		// Arrange
		var (start, hidden) = (CreateContent("start"), CreateContent("hidden").Route("hidden").FlyoutItemIsVisible(false));
		var shell = new Shell().Items(start, hidden);

		// Act
		await shell.GoToAsync("//hidden");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(((IShellController)shell).GenerateFlyoutGrouping().SelectMany(static group => group), Is.EqualTo(new[] { start }));
			Assert.That(shell.CurrentPage.Title, Is.EqualTo("hidden page"));
		}
	}

	[Test]
	public void Title_DerivedShellItems_KeepTheirType()
	{
		// Act
		var tabBar = new DerivedTabBar().Title("tabs").FlyoutDisplayOptions(FlyoutDisplayOptions.AsMultipleItems);
		var tab = new DerivedTab().Title("tab").BadgeText("1");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(tabBar, Is.InstanceOf<DerivedTabBar>());
			Assert.That(tab, Is.InstanceOf<DerivedTab>());
			Assert.That((tabBar.Title, tab.Title), Is.EqualTo(("tabs", "tab")));
		}
	}

	static ShellContent CreateContent(string title) => new ShellContent().Title(title).Content(new ContentPage { Title = $"{title} page" });

	sealed class DerivedTabBar : TabBar;

	sealed class DerivedTab : Tab;
}