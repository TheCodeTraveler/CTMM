namespace CommunityToolkit.Maui.Markup;

/// <summary>Implemented by a page or view that creates its UI in its constructor, so that Markup can create the UI again after each .NET Hot Reload</summary>
public interface IRebuildOnHotReload
{
	/// <summary>Assigns the UI again. A source generator implements it with a copy of the statement in the constructor that sets <c>Content</c></summary>
	protected internal void __RebuildContent() { }
}
