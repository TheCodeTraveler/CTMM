using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates the UI of a page or view again after each .NET Hot Reload</summary>
/// <remarks>
/// <para>Put it on a page or view, make the class <c>partial</c>, and set <c>Content</c> in the constructor or in one method without parameters.</para>
/// <para>After each .NET Hot Reload, Markup sets <c>Content</c> again. Everything in the constructor that the UI needs runs again too, such as the locals, the fields with views and the event handlers of those views. The rest of the constructor doesn't, such as <c>Title</c>, <c>ToolbarItems</c> and <c>BindingContext</c>. The scroll position and text that isn't bound are lost. A page that was closed during an edit is rebuilt when it opens again.</para>
/// <para>Put the attribute on the class before you start the app: .NET Hot Reload can't add it to a running app. A page that derives from this one needs the attribute too.</para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[Conditional("DEBUG")]
public sealed class RebuildOnHotReloadAttribute : Attribute;
