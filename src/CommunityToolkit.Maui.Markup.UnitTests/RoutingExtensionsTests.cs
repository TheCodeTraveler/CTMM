using System.Globalization;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class RoutingExtensionsTests : BaseMarkupTestFixture
{
	[Test]
	public async Task Route_BeforeOrAfterItems_OpensTheItem([Values] bool isRouteSetFirst)
	{
		// Arrange
		var target = CreateContent("target");
		var shell = new Shell().Items(CreateContent("start"));

		// Act
		if (isRouteSetFirst)
		{
			shell.Items(new TabBar().Items(target.Route("target-route")));
		}
		else
		{
			shell.Items(new TabBar().Items(target));
			target.Route("target-route");
		}

		await shell.GoToAsync("//target-route");

		// Assert
		Assert.That(shell.CurrentPage.Title, Is.EqualTo("target page"));
	}

	[Test]
	public async Task Route_TurkishOrAzerbaijaniCulture_IsUnchangedAndOpensTheItem([Values("tr-TR", "az-Latn-AZ")] string cultureName, [Values("ISIK", "iI", "ıİ")] string route)
	{
		// Arrange
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
		var shell = new Shell().Items(CreateContent("start"), new TabBar().Items(CreateContent("target").Route(route)));

		// Act
		await shell.GoToAsync($"//{route}");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(shell.CurrentItem.CurrentItem.CurrentItem.Route, Is.EqualTo(route));
			Assert.That(shell.CurrentPage.Title, Is.EqualTo("target page"));
		}
	}

	[Test]
	public void Route_Null_ThrowsArgumentNullException()
	{
		// Act & Assert
		var exception = Assert.Throws<ArgumentNullException>(static () => new Tab().Route(null!));
		Assert.That(exception.ParamName, Is.EqualTo("route"));
	}

	[Test]
	public void Route_SecondContentWithTheSameRoute_ThrowsAsInMaui()
	{
		// Arrange
		var second = CreateContent("second");
		_ = new Tab().Items(CreateContent("first").Route("same"), second);

		// Act & Assert
		Assert.Throws<ArgumentException>(() => second.Route("same"));
	}

	[Test]
	public void Route_PageAndDerivedShellItem_KeepTheirType()
	{
		// Act
		var page = new DerivedPage().Route("page");
		var tab = new DerivedTab().Route("tab");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(page, Is.InstanceOf<DerivedPage>());
			Assert.That(tab, Is.InstanceOf<DerivedTab>());
			Assert.That((Routing.GetRoute(page), tab.Route), Is.EqualTo(("page", "tab")));
		}
	}

	static ShellContent CreateContent(string title) => new ShellContent().Title(title).Content(new ContentPage { Title = $"{title} page" });

	sealed class DerivedPage : ContentPage;

	sealed class DerivedTab : Tab;
}