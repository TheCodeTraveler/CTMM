using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates the UI of a page or view again after each .NET Hot Reload</summary>
/// <remarks>
/// <para>Put it on a page or view that has <c>Content</c>, make the class <c>partial</c>, and set <c>Content</c> in the constructor or in one method without parameters.</para>
/// <para>After each .NET Hot Reload, Markup sets <c>Content</c> again. Everything in the constructor that the UI needs runs again too, such as the locals, the fields with views and the event handlers of those views. The rest of the constructor doesn't, such as <c>Title</c>, <c>ToolbarItems</c> and <c>BindingContext</c>. When a method sets <c>Content</c>, the whole method runs again. So keep what must happen only once in the constructor itself, such as creating the view model, adding to <c>ToolbarItems</c> and subscribing to events of other objects. The scroll position and text that isn't bound are lost. A page that was closed during an edit is rebuilt when it opens again.</para>
/// <para>Many pages fill their views in <c>OnAppearing</c>, and after a Hot Reload those views are new and empty. So for a page that is on screen and whose <c>OnAppearing</c> uses one of its views, Markup runs <c>OnDisappearing</c>, creates the UI again, and runs <c>OnAppearing</c>. Views that another method fills, such as <c>OnNavigatedTo</c> or the <c>propertyChanged</c> callback of a bindable property, stay empty until that method runs again. So do the views of an <c>OnAppearing</c> that fills them only the first time.</para>
/// <para>A view that the class doesn't create together with its UI stays the same view, so an edit of it shows when the page opens again. Examples are a view that a base class creates, that a property creates on first use, or that only a click shows. When the constructor sets a placeholder and another method sets the real UI, the page shows the placeholder until that method runs again.</para>
/// <para>Put the attribute on the class before you start the app: .NET Hot Reload can't add it to a running app. A page that derives from this one needs the attribute too.</para>
/// <para>It works in Debug builds only: a Release build adds neither the attribute nor any generated code to the class. When Markup can't rebuild a class, the build warning MCTM024 says why.</para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[Conditional("DEBUG")]
public sealed class RebuildOnHotReloadAttribute : Attribute
{
	/// <summary>Creates the UI of the page or view again after each .NET Hot Reload</summary>
	/// <remarks>
	/// <para>Both parameters only matter for a page that is on screen and whose <c>OnAppearing</c> uses one of its views. Every other page or view only gets its UI again.</para>
	/// <para><c>OnDisappearing</c> usually stops what <c>OnAppearing</c> starts, so turn off both unless each works without the other. With only <paramref name="shouldRunOnAppearing"/> off, what <c>OnDisappearing</c> stops stays stopped until the page opens again. With only <paramref name="shouldRunOnDisappearing"/> off, <c>OnAppearing</c> starts everything once more after each edit.</para>
	/// </remarks>
	/// <param name="shouldRunOnDisappearing">Whether <c>OnDisappearing</c> runs before the page gets its UI again. Turn it off when it does something that you don't want after each edit, such as signing out or closing a connection</param>
	/// <param name="shouldRunOnAppearing">Whether <c>OnAppearing</c> runs after the page got its UI again. Turn it off when it does something that you don't want after each edit, such as loading data from a server or opening another page. The views that it fills are then empty until the page opens again</param>
	public RebuildOnHotReloadAttribute(bool shouldRunOnDisappearing = true, bool shouldRunOnAppearing = true)
	{
		ShouldRunOnDisappearing = shouldRunOnDisappearing;
		ShouldRunOnAppearing = shouldRunOnAppearing;
	}

	/// <summary>Whether <c>OnDisappearing</c> runs before a page that is on screen gets its UI again, when its <c>OnAppearing</c> uses one of its views</summary>
	public bool ShouldRunOnDisappearing { get; }

	/// <summary>Whether <c>OnAppearing</c> runs after a page that is on screen got its UI again, when it uses one of the page's views</summary>
	public bool ShouldRunOnAppearing { get; }
}