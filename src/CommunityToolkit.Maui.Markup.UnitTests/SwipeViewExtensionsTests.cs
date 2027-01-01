using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class SwipeViewExtensionsTests : BaseTestFixture
{
	static IEnumerable<TestCaseData> Sides => new Side[]
	{
		new("leftItems",
			static (view, items) => view.LeftItems(items),
			static (view, mode, items) => view.LeftItems(mode, items),
			static (view, mode, behavior, items) => view.LeftItems(mode, behavior, items),
			static view => view.LeftItems(SwipeMode.Reveal),
			static view => view.LeftItems,
			SwipeView.LeftItemsProperty),
		new("rightItems",
			static (view, items) => view.RightItems(items),
			static (view, mode, items) => view.RightItems(mode, items),
			static (view, mode, behavior, items) => view.RightItems(mode, behavior, items),
			static view => view.RightItems(SwipeMode.Reveal),
			static view => view.RightItems,
			SwipeView.RightItemsProperty),
		new("topItems",
			static (view, items) => view.TopItems(items),
			static (view, mode, items) => view.TopItems(mode, items),
			static (view, mode, behavior, items) => view.TopItems(mode, behavior, items),
			static view => view.TopItems(SwipeMode.Reveal),
			static view => view.TopItems,
			SwipeView.TopItemsProperty),
		new("bottomItems",
			static (view, items) => view.BottomItems(items),
			static (view, mode, items) => view.BottomItems(mode, items),
			static (view, mode, behavior, items) => view.BottomItems(mode, behavior, items),
			static view => view.BottomItems(SwipeMode.Reveal),
			static view => view.BottomItems,
			SwipeView.BottomItemsProperty)
	}.Select(static side => new TestCaseData(side).SetArgDisplayNames(side.ParameterName));

	[TestCaseSource(nameof(Sides))]
	public void SideItems_SwipeItems_SetsOnlyThatSide(Side side)
	{
		// Arrange
		var swipeView = new SwipeView();
		var items = new SwipeItems();

		// Act
		var actual = side.SetCollection(swipeView, items);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(swipeView));
			Assert.That(side.GetItems(swipeView), Is.SameAs(items));
			Assert.That(GetAllSides(swipeView).Count(collection => ReferenceEquals(collection, items)), Is.EqualTo(1));
		}
	}

	[TestCaseSource(nameof(Sides))]
	public void SideItems_NullSwipeItems_ThrowsAndKeepsTheOldItems(Side side)
	{
		// Arrange
		var oldItems = new SwipeItems();
		var swipeView = side.SetCollection(new SwipeView(), oldItems);

		// Act & Assert
		Assert.That(() => side.SetCollection(swipeView, null!), Throws.ArgumentNullException.With.Property(nameof(ArgumentNullException.ParamName)).EqualTo(side.ParameterName));
		Assert.That(side.GetItems(swipeView), Is.SameAs(oldItems));
	}

	[TestCaseSource(nameof(Sides))]
	public void SideItems_ModeAndItems_ReplacesExistingItemsWithTheItemsInOrder(Side side)
	{
		// Arrange
		var oldItems = new SwipeItems { new SwipeItem() };
		var swipeView = side.SetCollection(new SwipeView(), oldItems);
		var swipeItem = new SwipeItem();
		var swipeItemView = new SwipeItemView();

		// Act
		var actual = side.SetItems(swipeView, SwipeMode.Execute, [swipeItem, swipeItemView]);
		var newItems = side.GetItems(swipeView);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(swipeView));
			Assert.That(newItems, Is.Not.SameAs(oldItems));
			Assert.That(newItems.ToList(), Is.EqualTo(new Microsoft.Maui.Controls.ISwipeItem[] { swipeItem, swipeItemView }));
			Assert.That(newItems.Mode, Is.EqualTo(SwipeMode.Execute));
			Assert.That(newItems.SwipeBehaviorOnInvoked, Is.EqualTo(SwipeBehaviorOnInvoked.Auto));
			Assert.That(oldItems, Has.Count.EqualTo(1));
		}
	}

	[TestCaseSource(nameof(Sides))]
	public void SideItems_ModeBehaviorAndItems_SetsAllThree(Side side)
	{
		// Arrange
		var swipeItem = new SwipeItem();
		var swipeItemView = new SwipeItemView();

		// Act
		var swipeView = side.SetItemsWithBehavior(new SwipeView(), SwipeMode.Execute, SwipeBehaviorOnInvoked.RemainOpen, [swipeItemView, swipeItem]);
		var items = side.GetItems(swipeView);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(items.ToList(), Is.EqualTo(new Microsoft.Maui.Controls.ISwipeItem[] { swipeItemView, swipeItem }));
			Assert.That(items.Mode, Is.EqualTo(SwipeMode.Execute));
			Assert.That(items.SwipeBehaviorOnInvoked, Is.EqualTo(SwipeBehaviorOnInvoked.RemainOpen));
		}
	}

	[TestCaseSource(nameof(Sides))]
	public void SideItems_ModeAndItems_SetsTheModeAndBehaviorBeforeTheSwipeViewGetsTheCollection(Side side)
	{
		// Arrange
		var swipeView = new SwipeView();
		var received = new List<(SwipeMode Mode, SwipeBehaviorOnInvoked Behavior)>();
		swipeView.PropertyChanged += (_, e) =>
		{
			if (e.PropertyName == side.Property.PropertyName)
			{
				var items = side.GetItems(swipeView);
				received.Add((items.Mode, items.SwipeBehaviorOnInvoked));
			}
		};

		// Act
		side.SetItems(swipeView, SwipeMode.Execute, [new SwipeItem()]);
		side.SetItemsWithBehavior(swipeView, SwipeMode.Execute, SwipeBehaviorOnInvoked.Close, [new SwipeItem()]);

		// Assert
		Assert.That(received, Is.EqualTo(new[] { (SwipeMode.Execute, SwipeBehaviorOnInvoked.Auto), (SwipeMode.Execute, SwipeBehaviorOnInvoked.Close) }));
	}

	[TestCaseSource(nameof(Sides))]
	public void SideItems_ModeWithoutItems_ClearsThatSideAndTheBindingContextCanStillChange(Side side)
	{
		// Arrange
		var swipeView = side.SetItems(new SwipeView(), SwipeMode.Reveal, [new SwipeItem()]);
		var page = new ContentPage { Content = swipeView };

		// Act
		side.Clear(swipeView);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(side.GetItems(swipeView), Is.Empty);
			Assert.That(() => page.BindingContext = new object(), Throws.Nothing);
			Assert.That(() => swipeView.BindingContext = new object(), Throws.Nothing);
		}
	}

	[TestCase(true, 2)]
	[TestCase(false, 1)]
	public void RightItems_ConditionBetweenTwoLists_SetsTheChosenList(bool isAdmin, int expectedCount)
	{
		// Arrange
		var flagItem = new SwipeItem();
		var deleteItem = new SwipeItem();

		// Act
		var swipeView = new SwipeView().RightItems(SwipeMode.Reveal, isAdmin ? [flagItem, deleteItem] : [flagItem]);

		// Assert
		Assert.That(swipeView.RightItems, Has.Count.EqualTo(expectedCount));
	}

	[Test]
	public void SideItems_DerivedSwipeView_ReturnsTheDerivedType()
	{
		// Arrange
		var swipeView = new DerivedSwipeView();

		// Act
		DerivedSwipeView actual = swipeView
			.LeftItems(new SwipeItems())
			.RightItems(SwipeMode.Reveal, new SwipeItem())
			.TopItems(SwipeMode.Execute, SwipeBehaviorOnInvoked.Close, new SwipeItem())
			.BottomItems(SwipeMode.Reveal)
			.Threshold(60);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(actual, Is.SameAs(swipeView));
			Assert.That(actual.RightItems, Has.Count.EqualTo(1));
			Assert.That(actual.Threshold, Is.EqualTo(60));
		}
	}

	static SwipeItems[] GetAllSides(SwipeView swipeView) => [swipeView.LeftItems, swipeView.RightItems, swipeView.TopItems, swipeView.BottomItems];

	internal sealed record Side(
		string ParameterName,
		Func<SwipeView, SwipeItems, SwipeView> SetCollection,
		Func<SwipeView, SwipeMode, Microsoft.Maui.Controls.ISwipeItem[], SwipeView> SetItems,
		Func<SwipeView, SwipeMode, SwipeBehaviorOnInvoked, Microsoft.Maui.Controls.ISwipeItem[], SwipeView> SetItemsWithBehavior,
		Func<SwipeView, SwipeView> Clear,
		Func<SwipeView, SwipeItems> GetItems,
		BindableProperty Property);

	sealed class DerivedSwipeView : SwipeView;
}