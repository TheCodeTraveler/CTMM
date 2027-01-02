using Android.Graphics;
using Android.Widget;
using Color = Microsoft.Maui.Graphics.Color;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

static partial class NativeViews
{
	public static partial string? GetText(Label label) => (label.Handler?.PlatformView as TextView)?.Text;

	public static partial string? GetText(Entry entry) => (entry.Handler?.PlatformView as EditText)?.Text;

	public static partial Task<IReadOnlyList<Color>> DrawMiddleRowAsync(IPlatformViewHandler handler)
	{
		var view = handler.ContainerView ?? handler.PlatformView ?? throw new InvalidOperationException("The handler has no native view.");
		Assert.True(view.Width > 0 && view.Height > 0, $"The native view has no size: {view.Width} x {view.Height}.");

		using var bitmap = Bitmap.Config.Argb8888 is Bitmap.Config format ? Bitmap.CreateBitmap(view.Width, view.Height, format) : null;
		Assert.NotNull(bitmap);
		using var canvas = new Canvas(bitmap);
		view.Draw(canvas);

		var pixels = new int[bitmap.Width];
		bitmap.GetPixels(pixels, 0, bitmap.Width, 0, bitmap.Height / 2, bitmap.Width, 1);

		return Task.FromResult<IReadOnlyList<Color>>([.. pixels.Select(static pixel => Color.FromInt(pixel))]);
	}
}
