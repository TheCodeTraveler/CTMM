using CommunityToolkit.Maui.Markup;

namespace Calls;

public class HomePage : ContentPage;

public class AppShell : Shell
{
	// Reported. The comment names the builds: L = net11.0 library, A = Android, I = iOS, M = Mac Catalyst, W = Windows
	public static FlyoutItem Width() => new FlyoutItem().ShellFlyoutWidth(300); // LAW
	public static TabBar Height() => new TabBar().ShellFlyoutHeight(300); // LA
	public static FlyoutItem Backdrop() => new FlyoutItem().ShellFlyoutBackdrop(Brush.Red); // LW
	public static ShellContent Search() => new ShellContent().ShellSearchHandler(new SearchHandler()); // LAIM
	public static HomePage TabBarColor() => new HomePage().ShellTabBarTitleColor(Colors.Red); // LAIMW
	public static Tab PageRoute() => new Tab().Items(new HomePage().Route("home")); // LAIMW
	public static FlyoutItem OnlyOnAndroid() => OperatingSystem.IsAndroid() ? new FlyoutItem().ShellFlyoutWidth(300) : new FlyoutItem(); // LA
	public static DatePicker OpenCalendar() => new DatePicker().IsOpen(true); // LM MCTM022
	public static TimePicker OpenClock() => new TimePicker().IsOpen(true); // LM MCTM022
	public static Picker CloseList() => new Picker().IsOpen(false); // LM MCTM022

#if WITH_ERRORS
	public static ShellContent Navigation() => new ShellContent().Content(new NavigationPage(new HomePage())); // LAIMW
	public static ShellContent Tabs() => new ShellContent().ContentTemplate<TabbedPage>(); // LAIMW
	public static SearchHandler SearchColor() => new SearchHandler().ShellBackgroundColor(Colors.Red); // LAIMW
#endif

	// Silent: the same calls after each fix, and calls that work
	public static AppShell Moved() => new AppShell().FlyoutWidth(300).FlyoutHeight(300).FlyoutBackdrop(Brush.Red).Items(new FlyoutItem());
	public static ShellContent MovedColor() => new ShellContent().ShellTabBarTitleColor(Colors.Red).Content(new HomePage());
	public static Tab MovedRoute() => new Tab().Items(((ShellContent)new HomePage()).Route("home"));
	public static FlyoutItem LimitedWidth() => new FlyoutItem().Invoke(flyoutItem => { if (OperatingSystem.IsIOS()) { flyoutItem.ShellFlyoutWidth(300); } });
	public static TabBar LimitedHeight() => new TabBar().Invoke(tabBar => { if (!OperatingSystem.IsAndroid()) { tabBar.ShellFlyoutHeight(300); } });
	public static FlyoutItem LimitedBackdrop() => new FlyoutItem().Invoke(flyoutItem => { if (!OperatingSystem.IsWindows()) { flyoutItem.ShellFlyoutBackdrop(Brush.Red); } });
	public static ShellContent LimitedSearch() => new ShellContent().Invoke(shellContent => { if (OperatingSystem.IsWindows()) { shellContent.ShellSearchHandler(new SearchHandler()); } });
	public static FlyoutItem LimitedValue() => new FlyoutItem().ShellFlyoutWidth(OperatingSystem.IsIOS() ? 300 : -1);

	public static void LimitedStatement(FlyoutItem item)
	{
		if (!OperatingSystem.IsIOS())
		{
			return;
		}

		item.ShellFlyoutWidth(300);
	}

	public static DatePicker LimitedCalendar() => new DatePicker().Invoke(datePicker => { if (!OperatingSystem.IsMacCatalyst()) { datePicker.IsOpen(true); } });
	public static TimePicker LimitedClock() => new TimePicker().Invoke(timePicker => { if (!OperatingSystem.IsMacCatalyst()) { timePicker.IsOpen(true); } });
	public static Picker LimitedList() => new Picker().Invoke(picker => { if (!OperatingSystem.IsMacCatalyst()) { picker.IsOpen(false); } });
	public static Picker OpenedList() => new Picker().IsOpen(true);

	public static HomePage OnlySomePlatformsHaveIt() => new HomePage().ShellNavBarHasShadow(false).ShellNavBarVisibilityAnimationEnabled(false).ShellUnselectedColor(Colors.Red);
	public static HomePage OwnSearch() => new HomePage().ShellSearchHandler(new SearchHandler()).ShellBackButtonBehavior(new BackButtonBehavior());
	public static AppShell SomeUsers(bool isAdmin, ShellContent home, ShellContent admin) => new AppShell().Items(isAdmin ? [new HomePage(), new Tab().Items(home), new MenuItem()] : [new HomePage()]).Items(new TabBar().Items(isAdmin ? [home, admin] : [home]));

	public static DatePicker CheckedValue() => new DatePicker().IsOpen(!OperatingSystem.IsMacCatalyst());
	public static DatePicker OwnSubclass() => new PopoverDatePicker().IsOpen(true);
}

public class PopoverDatePicker : DatePicker;
