using UIKit;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

static partial class NativeViews
{
	public static partial string? GetText(Label label) => (label.Handler?.PlatformView as UILabel)?.Text;

	public static partial string? GetText(Entry entry) => (entry.Handler?.PlatformView as UITextField)?.Text;

	public static async partial Task<IReadOnlyList<Color>> DrawMiddleRowAsync(IPlatformViewHandler handler)
	{
		var view = handler.ContainerView ?? handler.PlatformView ?? throw new InvalidOperationException("The handler has no native view.");
		Assert.False(view.Bounds.IsEmpty, $"The native view has no size: {view.Bounds}.");

		view.LayoutIfNeeded();
		using var bitmap = await view.ToBitmap(handler.MauiContext ?? throw new InvalidOperationException("The handler has no MauiContext."));
		var middle = (int)bitmap.Size.Height / 2;

		return [.. Enumerable.Range(0, (int)bitmap.Size.Width).Select(x => bitmap.GetPixel(x, middle)).Select(static pixel => Color.FromRgba(pixel[0], pixel[1], pixel[2], pixel[3]))];
	}
}
