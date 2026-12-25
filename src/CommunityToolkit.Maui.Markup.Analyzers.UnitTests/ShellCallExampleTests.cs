using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Runs the code before and after each fix, and compares what .NET MAUI's platforms read from the two Shells.</summary>
[TestFixture]
public class ShellCallExampleTests
{
	static readonly Color red = Colors.Red;

	[OneTimeSetUp]
	public void SetDispatcherProvider() => DispatcherProvider.SetCurrent(new MockDispatcherProvider());

	[OneTimeTearDown]
	public void ResetDispatcherProvider() => DispatcherProvider.SetCurrent(null);

	[Test]
	public void Move_FlyoutSizeToTheShell_EveryPlatformReadsIt()
	{
		// Arrange
		var before = new Shell().Items(new FlyoutItem().ShellFlyoutWidth(300).ShellFlyoutHeight(400).ShellFlyoutBackdrop(Brush.Red).Items(new HomePage()), new FlyoutItem().Items(new HomePage()));

		// Act
		var after = new Shell().FlyoutWidth(300).FlyoutHeight(400).FlyoutBackdrop(Brush.Red).Items(new FlyoutItem().Items(new HomePage()), new FlyoutItem().Items(new HomePage()));

		// Assert
		Assert.That(FindPlatformsThatChange(before, after), Is.EqualTo(MauiPlatforms.Android | MauiPlatforms.Windows));
		using (Assert.EnterMultipleScope())
		{
			foreach (var item in after.Items.ToList())
			{
				after.CurrentItem(item);
				Assert.That(MauiShellReader.ReadAsEachPlatform(after).Select(static answers => answers.Answer), Is.SupersetOf(new object[] { 300d, 400d, Brush.Red }));
			}
		}
	}

	[Test]
	public void Move_TabBarColorToTheShellContent_EveryPlatformReadsIt()
	{
		// Arrange
		var before = new Shell().Items(new TabBar().Items(new ShellContent().Content(new HomePage().ShellTabBarTitleColor(red)), new HomePage()));
		// ContentTemplate<LoginPage>() would need an app's services to create the page
		var beforeInTemplate = new Shell().Items(new TabBar().Items(new ShellContent().ContentTemplate(new DataTemplate(static () => new LoginPage())), new HomePage()));
		var without = new Shell().Items(new TabBar().Items(new ShellContent().Content(new HomePage()), new HomePage()));

		// Act
		var afterInContent = new Shell().Items(new TabBar().Items(new ShellContent().ShellTabBarTitleColor(red).Content(new HomePage()), new HomePage()));
		var afterInItems = new Shell().Items(new TabBar().Items(((ShellContent)new HomePage()).ShellTabBarTitleColor(red), new HomePage()));
		var afterInTemplate = new Shell().Items(new TabBar().Items(new ShellContent().ShellTabBarTitleColor(red).ContentTemplate<HomePage>(), new HomePage()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(FindPlatformsThatChange(without, before), Is.EqualTo(MauiPlatforms.None));
			Assert.That(FindPlatformsThatChange(without, beforeInTemplate), Is.EqualTo(MauiPlatforms.None));
			Assert.That(FindPlatformsThatChange(without, afterInContent), Is.EqualTo(MauiPlatforms.All));
			Assert.That(new[] { afterInContent, afterInItems, afterInTemplate }.Select(FindTabBarTitleColor), Is.All.EqualTo(red));
		}
	}

	[Test]
	public void Move_FlyoutItemIsVisibleToTheShellContent_HidesTheRow()
	{
		// Arrange
		var before = CreateShell(new ShellContent().Content(new HomePage().ShellFlyoutItemIsVisible(false)));
		var without = CreateShell(new ShellContent().Content(new HomePage()));

		// Act
		var after = CreateShell(new ShellContent().FlyoutItemIsVisible(false).Content(new HomePage()));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(FindPlatformsThatChange(without, before), Is.EqualTo(MauiPlatforms.None));
			Assert.That(FindPlatformsThatChange(without, after), Is.EqualTo(MauiPlatforms.All));
		}

		static Shell CreateShell(ShellContent content) => new Shell().Items(new FlyoutItem().FlyoutDisplayOptions(FlyoutDisplayOptions.AsMultipleItems).Items(content, new DetailPage()));
	}

	[Test]
	public async Task Move_RouteToTheShellContent_OpensThePage()
	{
		// Arrange
		var before = new Shell().Items(new DetailPage(), new HomePage().Route("home"));
		var after = new Shell().Items(new DetailPage(), ((ShellContent)new HomePage()).Route("home"));
		var afterInContent = new Shell().Items(new DetailPage(), new ShellContent().Route("home").Content(new HomePage()));

		// Act
		await after.GoToAsync("//home");
		await afterInContent.GoToAsync("//home");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(async () => await before.GoToAsync("//home"), Throws.Exception);
			Assert.That(after.CurrentPage, Is.TypeOf<HomePage>());
			Assert.That(afterInContent.CurrentPage, Is.TypeOf<HomePage>());
		}
	}

	// The tests run on a computer, where IsIOS() is false. A check that is true here stands for it.
	[Test]
	public void Limit_WhereTheCheckIsTrueOrFalse_SetsTheValueOrLeavesTheItemAsItWas()
	{
		// Arrange
		var isTrueHere = OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

		// Act
		var limited = new FlyoutItem().Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } }).Title("Home");
		var set = new FlyoutItem().Invoke(flyoutItem => { if (isTrueHere) { flyoutItem.ShellFlyoutWidth(300); } }).Title("Home");
		var picked = new FlyoutItem().ShellFlyoutWidth(OperatingSystem.IsIOS() ? 300 : -1).Title("Home");

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That((limited.Title, set.Title), Is.EqualTo(("Home", "Home")));
			Assert.That(FindPlatformsThatChange(CreateShell(limited), CreateShell(new FlyoutItem())), Is.EqualTo(MauiPlatforms.None));
			Assert.That(FindPlatformsThatChange(CreateShell(set), CreateShell(new FlyoutItem().ShellFlyoutWidth(300))), Is.EqualTo(MauiPlatforms.None));
			Assert.That(limited.IsSet(Shell.FlyoutWidthProperty), Is.False);
			// Why the fix doesn't write this form: a value of -1 is a value too, and .NET MAUI's iOS and Android code then changes a bar
			Assert.That(picked.IsSet(Shell.FlyoutWidthProperty), Is.True);
		}

		static Shell CreateShell(FlyoutItem item) => new Shell().Items(item.Items(new HomePage()));
	}

	[TestCase(true)]
	[TestCase(false)]
	public void Limit_OtherObjectsAndAStatement_WorksLikeTheCallOrLikeNoCall(bool isTrue)
	{
		// Arrange
		var search = new SearchHandler();
		var item = new FlyoutItem();

		// Act
		var content = new ShellContent().Invoke(shellContent => { if (isTrue) { shellContent.ShellSearchHandler(search); } });
		var tabBar = new TabBar().Invoke(tabBar => { if (isTrue) { tabBar.ShellFlyoutHeight(300); } });
		if (isTrue)
		{
			item.ShellFlyoutWidth(300);
		}

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(FindPlatformsThatChange(CreateShell(new TabBar(), content), CreateShell(new TabBar(), new ShellContent())), Is.EqualTo(isTrue ? MauiPlatforms.Windows : MauiPlatforms.None));
			Assert.That(FindPlatformsThatChange(CreateShell(tabBar, new ShellContent()), CreateShell(new TabBar(), new ShellContent())), Is.EqualTo(isTrue ? MauiPlatforms.All & ~MauiPlatforms.Android : MauiPlatforms.None));
			Assert.That(FindPlatformsThatChange(CreateShell(item, new ShellContent()), CreateShell(new FlyoutItem(), new ShellContent())), Is.EqualTo(isTrue ? MauiPlatforms.iOS | MauiPlatforms.MacCatalyst : MauiPlatforms.None));
		}

		static Shell CreateShell(ShellItem item, ShellContent content) => new Shell().Items(item.Items(content.Content(new HomePage())));
	}

	[Test]
	public void Remove_CallThatWorksOnNoPlatform_ChangesNothing()
	{
		// Arrange
		var before = new Shell().Items(new HomePage().Content(new Grid().ShellNavBarIsVisible(false).Padding(12))).ShellPresentationMode(PresentationMode.Modal);

		// Act
		var after = new Shell().Items(new HomePage().Content(new Grid().Padding(12)));

		// Assert
		Assert.That(FindPlatformsThatChange(before, after), Is.EqualTo(MauiPlatforms.None));
	}

	[Test]
	public void RemoveNavigationPage_PageInContent_ShellShowsThePage()
	{
		// Arrange
		var before = new ShellContent().Content(new NavigationPage(new HomePage()));
		var after = new ShellContent().Content(new HomePage());

		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.Throws<NotSupportedException>(() => ((IShellContentController)before).GetOrCreateContent());
			Assert.That(((IShellContentController)after).GetOrCreateContent(), Is.TypeOf<HomePage>());
		}
	}

	[Test]
	public void Remove_ColorOnASearchHandler_NoLongerThrows()
	{
		// Act & Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.Throws<InvalidCastException>(static () => new SearchHandler().ShellBackgroundColor(Colors.Red).Placeholder("Search"));
			Assert.That(new SearchHandler().Placeholder("Search").Placeholder, Is.EqualTo("Search"));
		}
	}

	static MauiPlatforms FindPlatformsThatChange(Shell before, Shell after)
		=> MauiShellReader.ReadAsEachPlatform(before).Zip(MauiShellReader.ReadAsEachPlatform(after)).Where(static answers => !Equals(answers.First.Answer, answers.Second.Answer)).Aggregate(MauiPlatforms.None, static (all, answers) => all | answers.First.Platforms);

	static Color? FindTabBarTitleColor(Shell shell)
	{
		var observer = new AppearanceObserver();
		((IShellController)shell).AddAppearanceObserver(observer, shell.CurrentItem);

		return observer.TabBarTitleColor;
	}

	sealed class AppearanceObserver : IAppearanceObserver
	{
		public Color? TabBarTitleColor { get; private set; }

		public void OnAppearanceChanged(ShellAppearance appearance) => TabBarTitleColor = (appearance as IShellAppearanceElement)?.EffectiveTabBarTitleColor;
	}

	sealed class HomePage : ContentPage;

	sealed class DetailPage : ContentPage;

	sealed class LoginPage : ContentPage
	{
		public LoginPage() => this.ShellTabBarTitleColor(red);
	}
}