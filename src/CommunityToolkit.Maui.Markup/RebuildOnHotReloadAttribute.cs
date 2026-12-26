using System.Diagnostics;

namespace CommunityToolkit.Maui.Markup;

/// <summary>Creates the UI of a page or view again after each .NET Hot Reload</summary>
/// <remarks>
/// <para>Put it on a page or view, make the class <c>partial</c>, and set <c>Content</c> in the constructor or in a method that the constructor calls.</para>
/// <para>After each .NET Hot Reload, Markup sets <c>Content</c> again. Nothing else in the constructor runs again. The scroll position and text that isn't bound are lost. A page that was closed during an edit is rebuilt when it opens again.</para>
/// <para>Put the attribute on the class before you start the app: .NET Hot Reload can't add it to a running app. A page that derives from this one needs the attribute too.</para>
/// </remarks>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[Conditional("DEBUG")]
public sealed class RebuildOnHotReloadAttribute : Attribute;
