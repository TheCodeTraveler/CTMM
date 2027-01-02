using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.Graphics.Canvas;
using Microsoft.Maui.Graphics.Win2D;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using FrameworkElement = Microsoft.UI.Xaml.FrameworkElement;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

static partial class NativeViews
{
	public static partial string? GetText(Label label) => (label.Handler?.PlatformView as TextBlock)?.Text;

	public static partial string? GetText(Entry entry) => (entry.Handler?.PlatformView as TextBox)?.Text;

	public static partial Task<IReadOnlyList<Color>> DrawMiddleRowAsync(IPlatformViewHandler handler) =>
		handler.PlatformView is W2DGraphicsView shapeView
			? Task.FromResult(DrawMiddleRow(shapeView))
			: RenderMiddleRowAsync(
				handler.ContainerView ?? handler.PlatformView ?? throw new InvalidOperationException("The handler has no native view."),
				handler.MauiContext ?? throw new InvalidOperationException("The handler has no MauiContext."));

	static IReadOnlyList<Color> DrawMiddleRow(W2DGraphicsView shapeView)
	{
		var drawable = shapeView.Drawable ?? throw new InvalidOperationException("The native view has nothing to draw.");
		var (width, height) = ((float)shapeView.Width, (float)shapeView.Height);

		using var target = new CanvasRenderTarget(CanvasDevice.GetSharedDevice(), width, height, 96);
		using (var session = target.CreateDrawingSession())
		{
			session.Clear(Microsoft.UI.Colors.Transparent);
			drawable.Draw(new W2DCanvas { Session = session }, new RectF(0, 0, width, height));
		}

		return [.. target.GetPixelColors(0, (int)height / 2, (int)width, 1).Select(static pixel => Color.FromRgba(pixel.R, pixel.G, pixel.B, pixel.A))];
	}

	// XAML draws a brush only for an element in a window
	static Task<IReadOnlyList<Color>> RenderMiddleRowAsync(FrameworkElement view, IMauiContext mauiContext) =>
		view.AttachAndRun<IReadOnlyList<Color>>(async _ =>
		{
			IReadOnlyList<Color> row = [];
			await AssertHelpers.AssertEventually(async () =>
			{
				row = await RenderMiddleRowAsync(view);
				return row.Any(static pixel => pixel.Alpha > 0);
			}, timeout: 10_000, message: "The native view drew nothing within 10 seconds.");

			return row;
		}, mauiContext);

	static async Task<IReadOnlyList<Color>> RenderMiddleRowAsync(FrameworkElement view)
	{
		var bitmap = new RenderTargetBitmap();
		await bitmap.RenderAsync(view);
		var bytes = (await bitmap.GetPixelsAsync()).ToArray();
		var rowStart = bitmap.PixelHeight / 2 * bitmap.PixelWidth * 4;

		return [.. bytes.Skip(rowStart).Take(bitmap.PixelWidth * 4).Chunk(4).Select(static pixel => Color.FromRgba(pixel[2], pixel[1], pixel[0], pixel[3]))];
	}
}
