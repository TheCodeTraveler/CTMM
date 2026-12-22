using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class AppModeSnapshotTests
{
	[Test]
	public void SettableProperties_OfAControlInSource() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class Badge : View
		{
			public static readonly BindableProperty CountProperty = BindableProperty.Create(nameof(Count), typeof(int), typeof(Badge), 0);

			public int Count
			{
				get => (int)GetValue(CountProperty);
				set => SetValue(CountProperty, value);
			}

			public bool IsRound { get; set; }

			public Color? Accent { get; set; }

			public string Caption { get; set; } = "";
		}
		"""));

	[Test]
	public void InheritedProperties_OfANonMauiBase() => AssertSnapshot(AppModeHost.App(
		"""
		public class ChipBase : ContentView
		{
			public string Caption { get; set; } = "";
		}

		[GenerateMarkupExtensions]
		public class Chip : ChipBase
		{
			public double Elevation { get; set; }
		}
		"""));

	[Test]
	public void ClosedGenericBase() => AssertSnapshot(AppModeHost.App(
		"""
		public class DataGridBase<TRow> : View
		{
			public TRow? SelectedRow { get; set; }

			public IList<TRow> Rows { get; set; } = [];

			public double RowSpacing { get; set; }
		}

		[GenerateMarkupExtensions]
		public class OrderGrid : DataGridBase<string>
		{
		}
		"""));

	[Test]
	public void SealedControl_IsNotGeneric() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public sealed class Dot : View
		{
			public double Radius { get; set; }
		}
		"""));

	[Test]
	public void KeywordNames_AreEscaped() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class Lock : View
		{
			public string? Default { get; set; }

			public string? Event { get; set; }

			public string? Class { get; set; }
		}
		"""));

	[Test]
	public void CommandPair_HasThreeMethods() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class SearchView : View
		{
			public ICommand? Command { get; set; }

			public object? CommandParameter { get; set; }

			public ICommand? ClearCommand { get; set; }

			public bool ClearCommandParameter { get; set; }
		}
		"""));

	[Test]
	public void BindablePropertyAttribute_OnAPartialProperty() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public partial class Ribbon : View
		{
			[CommunityToolkit.Maui.BindableProperty]
			public partial string Title { get; set; }
		}

		// Stands for the implementation that CommunityToolkit.Maui's generator writes
		public partial class Ribbon
		{
			public partial string Title { get => ""; set { } }
		}
		"""));

	[Test]
	public void NestedControl() => AssertSnapshot(AppModeHost.App(
		"""
		public static class Controls
		{
			[GenerateMarkupExtensions]
			internal class Inner : View
			{
				public int Depth { get; set; }
			}
		}
		"""));

	[Test]
	public void FloatProperty_TakesADouble() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class Sketch : View
		{
			public float LineWidth { get; set; }
		}
		"""));

	[Test]
	public void ObliviousReferenceType_BecomesNullable() => AssertSnapshot(AppModeHost.App(
		"""
		#nullable disable
		[GenerateMarkupExtensions]
		public class Legacy : View
		{
			public string Caption { get; set; }

			public IList<string> Items { get; set; }
		}
		"""));

	[Test]
	public void SupportedOSPlatform_IsCopied() => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		[System.Runtime.Versioning.UnsupportedOSPlatform("windows")]
		public class Haptics : View
		{
			[System.Runtime.Versioning.SupportedOSPlatform("ios17.0")]
			[System.Runtime.Versioning.SupportedOSPlatform("android33.0")]
			public double Sharpness { get; set; }
		}
		"""));

	// DocumentationMode.None is how an app without GenerateDocumentationFile is compiled
	[TestCase(DocumentationMode.None)]
	[TestCase(DocumentationMode.Diagnose)]
	public void DocComment_OfTheProperty_IsUsed(DocumentationMode documentationMode) => AssertSnapshot(AppModeHost.App(
		"""
		[GenerateMarkupExtensions]
		public class Documented : View
		{
			/// <summary>Gets or sets the caption. This is a bindable property.</summary>
			public string? Caption { get; set; }

			/// <summary>
			/// Gets or set the radius
			/// of each <see cref="Documented"/>.
			/// </summary>
			public double Radius { get; set; }

			/// <summary>Specifies the sides &amp; corners.</summary>
			[System.ComponentModel.Category("Layout")]
			public int Sides { get; set; }

			/// <summary>Not <closed></summary>
			public int Broken { get; set; }

			// Not a documentation comment
			public int Plain { get; set; }
		}
		"""), documentationMode);

	[Test]
	public void AssemblyAttribute_ForCommunityToolkitExpander() => AssertSnapshot(AppModeHost.App(
		"",
		"[assembly: GenerateMarkupExtensions(typeof(CommunityToolkit.Maui.Views.Expander))]"));

	static void AssertSnapshot(string source, DocumentationMode documentationMode = DocumentationMode.Parse, [System.Runtime.CompilerServices.CallerMemberName] string testName = "") =>
		Snapshot.AssertMatches($"AppMode/{testName}.txt", AppModeHost.Generate(source, parseOptions: GeneratorTestHost.ParseOptions.WithDocumentationMode(documentationMode)));
}
