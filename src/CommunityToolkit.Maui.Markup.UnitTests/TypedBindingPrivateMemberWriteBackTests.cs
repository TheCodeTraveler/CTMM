#pragma warning disable MCTM010, MCTM012 // These tests run the bindings that the analyzer reports, to prove what they do at run time
using System.Linq.Expressions;
using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.UnitTests;

// The bindings are written inside the classes that declare the members, which is where C# lets them be written
class TypedBindingPrivateMemberWriteBackTests : BaseMarkupTestFixture
{
	[Test]
	public void PrivateMembersOfAPageBoundToItselfAreWrittenBack()
	{
		// Arrange
		var page = new SettingsPage();

		// Act
		page.EditEveryControl();

		// Assert
		Assert.That(page.GetValues(), Is.EqualTo("True|field|middle|struct|0.75"));
	}

	[Test]
	public void MembersWhoseSetterIsAsAccessibleAsTheGetterAreWrittenBack()
	{
		// Arrange
		var viewModel = new AccessViewModel();

		// Act
		viewModel.EditEveryWritableMember();

		// Assert
		Assert.That(viewModel.GetWritableValues(), Is.EqualTo("edited|edited|edited|edited"));
	}

	[Test]
	public void MembersWhoseSetterIsLessAccessibleThanTheGetterAreWrittenBackFromTheirOwnClass()
	{
		// Arrange
		var viewModel = new AccessViewModel();

		// Act
		viewModel.EditEveryLessAccessibleMember();

		// Assert
		Assert.That(viewModel.GetLessAccessibleValues(), Is.EqualTo("edited|edited|edited|edited|edited"));
	}

	[Test]
	public void LambdasInVariablesOnlyReadMembersWhoseSetterIsLessAccessible()
	{
		// Arrange
		var viewModel = new AccessViewModel();
		var initialValues = viewModel.GetLessAccessibleValues();

		// Act
		viewModel.EditEveryLessAccessibleMemberFromVariables();

		// Assert
		Assert.That(viewModel.GetLessAccessibleValues(), Is.EqualTo(initialValues));
	}

	static void Type(string text, params ReadOnlySpan<Entry> entries)
	{
		foreach (var entry in entries)
		{
			entry.Text = text;
		}
	}

	sealed class SettingsPage : ContentPage
	{
		string field = "";

		bool IsEnabledSetting { get; set; }

		Details Middle { get; } = new();

		Point Location { get; set; }

		double Volume { get; set; }

		public void EditEveryControl()
		{
			var toggle = new Microsoft.Maui.Controls.Switch().BindTwoWay(Microsoft.Maui.Controls.Switch.IsToggledProperty, static (SettingsPage page) => page.IsEnabledSetting, source: this);
			var fieldEntry = new Entry().BindTwoWay(Entry.TextProperty, static (SettingsPage page) => page.field, source: this);
			var middleEntry = new Entry().BindTwoWay(Entry.TextProperty, static (SettingsPage page) => page.Middle.Name, source: this);
			var structEntry = new Entry().BindTwoWay(Entry.TextProperty, static (SettingsPage page) => page.Location.Name, source: this);
			var slider = new Slider().BindTwoWay(Slider.ValueProperty, static (SettingsPage page) => page.Volume, source: this);

			toggle.IsToggled = true;
			fieldEntry.Text = "field";
			middleEntry.Text = "middle";
			structEntry.Text = "struct";
			slider.Value = 0.75;
		}

		public string GetValues() => FormattableString.Invariant($"{IsEnabledSetting}|{field}|{Middle.Name}|{Location.Name}|{Volume}");

		sealed class Details
		{
			public string Name { get; set; } = "";
		}

		struct Point
		{
			public string Name { get; set; }
		}
	}

	class AccessViewModel
	{
		protected string PrivateGetter { private get; set; } = "initial";

		protected string Protected { get; set; } = "initial";

		private protected string PrivateProtected { get; set; } = "initial";

		protected string PrivateProtectedGetter { private protected get; set; } = "initial";

		public string PrivateSet { get; private set; } = "initial";

		public string ProtectedSet { get; protected set; } = "initial";

		public string PrivateProtectedSet { get; private protected set; } = "initial";

		internal string InternalPrivateSet { get; private set; } = "initial";

		protected string ProtectedPrivateSet { get; private set; } = "initial";

		public void EditEveryWritableMember() => Type("edited",
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.PrivateGetter, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.Protected, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.PrivateProtected, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.PrivateProtectedGetter, source: this));

		public string GetWritableValues() => $"{PrivateGetter}|{Protected}|{PrivateProtected}|{PrivateProtectedGetter}";

		// Markup's source generator tells the binding that it is written inside this class, where C# can write { get; private set; }
		public void EditEveryLessAccessibleMember() => Type("edited",
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.PrivateSet, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.ProtectedSet, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.PrivateProtectedSet, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.InternalPrivateSet, source: this),
			new Entry().BindTwoWay(Entry.TextProperty, static (AccessViewModel vm) => vm.ProtectedPrivateSet, source: this));

		// A lambda in a variable keeps the run-time path, which can't tell where the binding is written
		public void EditEveryLessAccessibleMemberFromVariables()
		{
			Expression<Func<AccessViewModel, string>> privateSet = static vm => vm.PrivateSet;
			Expression<Func<AccessViewModel, string>> protectedSet = static vm => vm.ProtectedSet;
			Expression<Func<AccessViewModel, string>> privateProtectedSet = static vm => vm.PrivateProtectedSet;
			Expression<Func<AccessViewModel, string>> internalPrivateSet = static vm => vm.InternalPrivateSet;
			Expression<Func<AccessViewModel, string>> protectedPrivateSet = static vm => vm.ProtectedPrivateSet;

			Type("edited",
				new Entry().BindTwoWay(Entry.TextProperty, privateSet, source: this),
				new Entry().BindTwoWay(Entry.TextProperty, protectedSet, source: this),
				new Entry().BindTwoWay(Entry.TextProperty, privateProtectedSet, source: this),
				new Entry().BindTwoWay(Entry.TextProperty, internalPrivateSet, source: this),
				new Entry().BindTwoWay(Entry.TextProperty, protectedPrivateSet, source: this));
		}

		public string GetLessAccessibleValues() => $"{PrivateSet}|{ProtectedSet}|{PrivateProtectedSet}|{InternalPrivateSet}|{ProtectedPrivateSet}";
	}
}