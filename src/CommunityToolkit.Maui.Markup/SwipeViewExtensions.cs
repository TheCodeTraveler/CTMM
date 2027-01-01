namespace CommunityToolkit.Maui.Markup;

/// <summary>Fluent extension methods for <see cref="SwipeView"/>.</summary>
public static partial class SwipeViewExtensions
{
	/// <summary>Sets <see cref="SwipeView.LeftItems"/>, the items that appear when the user swipes to the right. Replaces the items it already has.</summary>
	/// <remarks>
	/// Give each <see cref="SwipeView"/> its own <see cref="SwipeItems"/> and items: a shared one gets the binding context of whichever <see cref="SwipeView"/> last took it or last changed its own binding context.
	/// To clear this side, call <c>LeftItems(SwipeMode.Reveal)</c>. For the other sides, call <see cref="RightItems{TSwipeView}(TSwipeView, SwipeItems)"/>, <see cref="TopItems{TSwipeView}(TSwipeView, SwipeItems)"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeItems)"/>.
	/// </remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="leftItems">The items, with their <see cref="SwipeItems.Mode"/> and <see cref="SwipeItems.SwipeBehaviorOnInvoked"/>.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="leftItems"/> is null.</exception>
	public static TSwipeView LeftItems<TSwipeView>(this TSwipeView swipeView, SwipeItems leftItems) where TSwipeView : SwipeView
	{
		// .NET MAUI accepts null, and throws later: when the binding context changes or the user swipes
		ArgumentNullException.ThrowIfNull(leftItems);

		swipeView.LeftItems = leftItems;
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.RightItems"/>, the items that appear when the user swipes to the left. Replaces the items it already has.</summary>
	/// <remarks>
	/// Give each <see cref="SwipeView"/> its own <see cref="SwipeItems"/> and items: a shared one gets the binding context of whichever <see cref="SwipeView"/> last took it or last changed its own binding context.
	/// To clear this side, call <c>RightItems(SwipeMode.Reveal)</c>. For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeItems)"/>, <see cref="TopItems{TSwipeView}(TSwipeView, SwipeItems)"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeItems)"/>.
	/// </remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="rightItems">The items, with their <see cref="SwipeItems.Mode"/> and <see cref="SwipeItems.SwipeBehaviorOnInvoked"/>.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="rightItems"/> is null.</exception>
	public static TSwipeView RightItems<TSwipeView>(this TSwipeView swipeView, SwipeItems rightItems) where TSwipeView : SwipeView
	{
		// .NET MAUI accepts null, and throws later: when the binding context changes or the user swipes
		ArgumentNullException.ThrowIfNull(rightItems);

		swipeView.RightItems = rightItems;
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.TopItems"/>, the items that appear when the user swipes down. Replaces the items it already has.</summary>
	/// <remarks>
	/// Give each <see cref="SwipeView"/> its own <see cref="SwipeItems"/> and items: a shared one gets the binding context of whichever <see cref="SwipeView"/> last took it or last changed its own binding context.
	/// To clear this side, call <c>TopItems(SwipeMode.Reveal)</c>. For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeItems)"/>, <see cref="RightItems{TSwipeView}(TSwipeView, SwipeItems)"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeItems)"/>.
	/// </remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="topItems">The items, with their <see cref="SwipeItems.Mode"/> and <see cref="SwipeItems.SwipeBehaviorOnInvoked"/>.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="topItems"/> is null.</exception>
	public static TSwipeView TopItems<TSwipeView>(this TSwipeView swipeView, SwipeItems topItems) where TSwipeView : SwipeView
	{
		// .NET MAUI accepts null, and throws later: when the binding context changes or the user swipes
		ArgumentNullException.ThrowIfNull(topItems);

		swipeView.TopItems = topItems;
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.BottomItems"/>, the items that appear when the user swipes up. Replaces the items it already has.</summary>
	/// <remarks>
	/// Give each <see cref="SwipeView"/> its own <see cref="SwipeItems"/> and items: a shared one gets the binding context of whichever <see cref="SwipeView"/> last took it or last changed its own binding context.
	/// To clear this side, call <c>BottomItems(SwipeMode.Reveal)</c>. For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeItems)"/>, <see cref="RightItems{TSwipeView}(TSwipeView, SwipeItems)"/> and <see cref="TopItems{TSwipeView}(TSwipeView, SwipeItems)"/>.
	/// </remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="bottomItems">The items, with their <see cref="SwipeItems.Mode"/> and <see cref="SwipeItems.SwipeBehaviorOnInvoked"/>.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	/// <exception cref="ArgumentNullException"><paramref name="bottomItems"/> is null.</exception>
	public static TSwipeView BottomItems<TSwipeView>(this TSwipeView swipeView, SwipeItems bottomItems) where TSwipeView : SwipeView
	{
		// .NET MAUI accepts null, and throws later: when the binding context changes or the user swipes
		ArgumentNullException.ThrowIfNull(bottomItems);

		swipeView.BottomItems = bottomItems;
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.LeftItems"/>, the items that appear when the user swipes to the right, and what the swipe does with them. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="RightItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="TopItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView LeftItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.LeftItems = new SwipeItems([.. items]) { Mode = mode };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.RightItems"/>, the items that appear when the user swipes to the left, and what the swipe does with them. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="TopItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView RightItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.RightItems = new SwipeItems([.. items]) { Mode = mode };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.TopItems"/>, the items that appear when the user swipes down, and what the swipe does with them. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="RightItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView TopItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.TopItems = new SwipeItems([.. items]) { Mode = mode };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.BottomItems"/>, the items that appear when the user swipes up, and what the swipe does with them. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="RightItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="TopItems{TSwipeView}(TSwipeView, SwipeMode, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView BottomItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.BottomItems = new SwipeItems([.. items]) { Mode = mode };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.LeftItems"/>, the items that appear when the user swipes to the right, what the swipe does with them and whether the swipe view closes after an item runs. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="RightItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="TopItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="swipeBehaviorOnInvoked">What happens to the swipe view after an item runs: <see cref="SwipeBehaviorOnInvoked.RemainOpen"/> keeps it open, and <see cref="SwipeBehaviorOnInvoked.Close"/> closes it. <see cref="SwipeBehaviorOnInvoked.Auto"/> closes it too, except on Windows in <see cref="SwipeMode.Execute"/> mode, where it stays open.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView LeftItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, SwipeBehaviorOnInvoked swipeBehaviorOnInvoked, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.LeftItems = new SwipeItems([.. items]) { Mode = mode, SwipeBehaviorOnInvoked = swipeBehaviorOnInvoked };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.RightItems"/>, the items that appear when the user swipes to the left, what the swipe does with them and whether the swipe view closes after an item runs. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="TopItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="swipeBehaviorOnInvoked">What happens to the swipe view after an item runs: <see cref="SwipeBehaviorOnInvoked.RemainOpen"/> keeps it open, and <see cref="SwipeBehaviorOnInvoked.Close"/> closes it. <see cref="SwipeBehaviorOnInvoked.Auto"/> closes it too, except on Windows in <see cref="SwipeMode.Execute"/> mode, where it stays open.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView RightItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, SwipeBehaviorOnInvoked swipeBehaviorOnInvoked, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.RightItems = new SwipeItems([.. items]) { Mode = mode, SwipeBehaviorOnInvoked = swipeBehaviorOnInvoked };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.TopItems"/>, the items that appear when the user swipes down, what the swipe does with them and whether the swipe view closes after an item runs. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="RightItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="BottomItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="swipeBehaviorOnInvoked">What happens to the swipe view after an item runs: <see cref="SwipeBehaviorOnInvoked.RemainOpen"/> keeps it open, and <see cref="SwipeBehaviorOnInvoked.Close"/> closes it. <see cref="SwipeBehaviorOnInvoked.Auto"/> closes it too, except on Windows in <see cref="SwipeMode.Execute"/> mode, where it stays open.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView TopItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, SwipeBehaviorOnInvoked swipeBehaviorOnInvoked, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.TopItems = new SwipeItems([.. items]) { Mode = mode, SwipeBehaviorOnInvoked = swipeBehaviorOnInvoked };
		return swipeView;
	}

	/// <summary>Sets <see cref="SwipeView.BottomItems"/>, the items that appear when the user swipes up, what the swipe does with them and whether the swipe view closes after an item runs. Replaces the items it already has.</summary>
	/// <remarks>For the other sides, call <see cref="LeftItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>, <see cref="RightItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/> and <see cref="TopItems{TSwipeView}(TSwipeView, SwipeMode, SwipeBehaviorOnInvoked, ReadOnlySpan{Microsoft.Maui.Controls.ISwipeItem})"/>.</remarks>
	/// <typeparam name="TSwipeView">The type of the <paramref name="swipeView"/>.</typeparam>
	/// <param name="swipeView">The <see cref="SwipeView"/> to change.</param>
	/// <param name="mode"><see cref="SwipeMode.Reveal"/> shows the items. <see cref="SwipeMode.Execute"/> runs the first visible item when the user swipes far enough and lets go.</param>
	/// <param name="swipeBehaviorOnInvoked">What happens to the swipe view after an item runs: <see cref="SwipeBehaviorOnInvoked.RemainOpen"/> keeps it open, and <see cref="SwipeBehaviorOnInvoked.Close"/> closes it. <see cref="SwipeBehaviorOnInvoked.Auto"/> closes it too, except on Windows in <see cref="SwipeMode.Execute"/> mode, where it stays open.</param>
	/// <param name="items">The items to show: <see cref="SwipeItem"/> and <see cref="SwipeItemView"/>, in any mix. Windows doesn't show a <see cref="SwipeItemView"/>. For an item that is only there sometimes, choose between two lists: <c>isAdmin ? [flagItem, deleteItem] : [flagItem]</c>. Without items, this side is empty.</param>
	/// <returns>The same <paramref name="swipeView"/>, so calls chain.</returns>
	public static TSwipeView BottomItems<TSwipeView>(this TSwipeView swipeView, SwipeMode mode, SwipeBehaviorOnInvoked swipeBehaviorOnInvoked, params ReadOnlySpan<Microsoft.Maui.Controls.ISwipeItem> items) where TSwipeView : SwipeView
	{
		swipeView.BottomItems = new SwipeItems([.. items]) { Mode = mode, SwipeBehaviorOnInvoked = swipeBehaviorOnInvoked };
		return swipeView;
	}
}