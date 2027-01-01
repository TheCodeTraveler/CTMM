using System.ComponentModel;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// How the RefreshView methods act together. GeneratedMethodTests checks that each one sets its property.
class RefreshViewTests : BaseTestFixture
{
	[Test]
	public void IsRefreshing_BeforeCommand_DoesNotRunTheCommand()
	{
		// Arrange
		var executeCount = 0;
		var command = new Command(() => executeCount++);

		// Act
		new RefreshView().IsRefreshing(true).Command(command);

		// Assert
		Assert.That(executeCount, Is.Zero);
	}

	[Test]
	public void IsRefreshing_AfterCommandAndParameter_RunsTheCommandOnceWithTheParameter()
	{
		// Arrange
		var parameters = new List<object?>();
		var command = new Command(parameters.Add);

		// Act
		new RefreshView().Command(command, "news").IsRefreshing(true);

		// Assert
		Assert.That(parameters, Is.EqualTo(new[] { "news" }));
	}

	[Test]
	public void IsRefreshEnabled_FalseWhileRefreshing_EndsTheRefresh()
	{
		// Arrange
		var refreshView = new RefreshView().IsRefreshing(true);
		Assume.That(refreshView.IsRefreshing, Is.True);

		// Act
		refreshView.IsRefreshEnabled(false);

		// Assert
		Assert.That(refreshView.IsRefreshing, Is.False);
	}

	[TestCase(true)]
	[TestCase(false)]
	public void IsRefreshEnabled_CommandCanExecuteChanges_KeepsTheValueThatWasSet(bool isRefreshEnabled)
	{
		// Arrange
		var canExecute = true;
		var command = new Command(static () => { }, () => canExecute);
		var refreshView = new RefreshView().Command(command).IsRefreshEnabled(isRefreshEnabled);

		// Act
		canExecute = false;
		command.ChangeCanExecute();
		var whileTheCommandCannotExecute = refreshView.IsRefreshEnabled;

		canExecute = true;
		command.ChangeCanExecute();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(whileTheCommandCannotExecute, Is.False);
			Assert.That(refreshView.IsRefreshEnabled, Is.EqualTo(isRefreshEnabled));
		}
	}

	[Test]
	public void BindTwoWayIsRefreshing_AfterTheRefreshViewMethods_SyncsBothWays()
	{
		// Arrange
		var executeCount = 0;
		var viewModel = new RefreshViewModel();
		var refreshView = new RefreshView { BindingContext = viewModel }
			.RefreshColor(Colors.Red)
			.Command(new Command(() => executeCount++))
			.BindTwoWay(RefreshView.IsRefreshingProperty, static (RefreshViewModel vm) => vm.IsRefreshing);

		// Act
		viewModel.IsRefreshing = true;
		var shownWhenTheViewModelSetsIt = refreshView.IsRefreshing;

		refreshView.IsRefreshing(false);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(shownWhenTheViewModelSetsIt, Is.True);
			Assert.That(executeCount, Is.EqualTo(1));
			Assert.That(viewModel.IsRefreshing, Is.False);
		}
	}

	sealed class RefreshViewModel : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;

		public bool IsRefreshing
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new(nameof(IsRefreshing)));
			}
		}
	}
}