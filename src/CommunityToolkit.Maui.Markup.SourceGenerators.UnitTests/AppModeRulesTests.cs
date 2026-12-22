using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class AppModeRulesTests
{
	[Test]
	public void TwoControls_SharingABase_EmitTheBaseOnce()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			public class ButtonBase : ContentView
			{
				public double CornerRadius { get; set; }
			}

			[GenerateMarkupExtensions]
			public class SfButton : ButtonBase { }

			[GenerateMarkupExtensions]
			public class SfChip : ButtonBase { }
			""");

		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Is.EqualTo(new[] { "Demo_ButtonBase_MarkupExtensions.g.cs" }));
		AppModeHost.AssertCalls(source,
			("new SfButton().CornerRadius(8)", "Demo_ButtonBase_MarkupExtensions"),
			("new SfChip().CornerRadius(8)", "Demo_ButtonBase_MarkupExtensions"),
			("new ButtonBase().CornerRadius(8)", "Demo_ButtonBase_MarkupExtensions"));
	}

	[Test]
	public void TwoControls_WithTheSameSimpleName_DoNotCollide()
	{
		// Arrange
		var source = AppModeHost.Usings +
			"""
			namespace Demo
			{
				[GenerateMarkupExtensions]
				public class Badge : ContentView
				{
					public int Count { get; set; }
				}
			}

			namespace Other
			{
				[GenerateMarkupExtensions]
				public class Badge : ContentView
				{
					public int Count { get; set; }
				}
			}
			""";

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Demo.Badge().Count(1)", "Demo_Badge_MarkupExtensions"),
			("new Other.Badge().Count(1)", "Other_Badge_MarkupExtensions"));
	}

	[Test]
	public void ControlsFromTwoAssemblies_AreBothEmitted()
	{
		// Arrange
		MetadataReference[] libraries =
		[
			AppModeHost.CompileLibrary("LibraryA", AppModeHost.Usings + "namespace LibraryA; public class Gauge : ContentView { public double Level { get; set; } }"),
			AppModeHost.CompileLibrary("LibraryB", AppModeHost.Usings + "namespace LibraryB; public class Gauge : ContentView { public double Level { get; set; } }")
		];
		var source = AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(LibraryA.Gauge))]\n[assembly: GenerateMarkupExtensions(typeof(LibraryB.Gauge))]");

		// Act & Assert
		AppModeHost.AssertCalls(source, libraries,
			("new LibraryA.Gauge().Level(1)", "LibraryA_Gauge_MarkupExtensions"),
			("new LibraryB.Gauge().Level(1)", "LibraryB_Gauge_MarkupExtensions"));
	}

	[Test]
	public void InterfaceCoveredText_IsSkipped() => AppModeHost.AssertCalls(TextControl,
		("new Avatar().Text(\"a\")", "ElementExtensions"),
		("new Avatar().TextColor(Colors.Red)", "ElementExtensions"),
		("new Avatar().FontSize(12)", "ElementExtensions"),
		("new Avatar().CharacterSpacing(1)", "Demo_Avatar_MarkupExtensions"));

	// Markup's Font() takes a family name and more, so it doesn't compete with a method that takes a Font
	[Test]
	public void UnrelatedParameterType_IsEmitted() => AppModeHost.AssertCalls(TextControl,
		("new Avatar().Font(Microsoft.Maui.Font.Default)", "Demo_Avatar_MarkupExtensions"),
		("new Avatar().Font(\"family\")", "ElementExtensions"));

	[Test]
	public void SizeOfTypeDouble_IsSkipped() => AppModeHost.AssertCalls(
		AppModeHost.App("[GenerateMarkupExtensions] public class Seat : ContentView { public double Size { get; set; } }"),
		("new Seat().Size(2)", "VisualElementExtensions"),
		("new Seat().Size(2.5)", "VisualElementExtensions"));

	// The method would take a double, the same as Markup's Size()
	[Test]
	public void SizeOfTypeFloat_IsSkipped() => AppModeHost.AssertCalls(
		AppModeHost.App("[GenerateMarkupExtensions] public class Seat : ContentView { public float Size { get; set; } }"),
		("new Seat().Size(2)", "VisualElementExtensions"),
		("new Seat().Size(2f)", "VisualElementExtensions"));

	[Test]
	public void ItemsSourceOnALayoutControl_IsSkipped() => AppModeHost.AssertCalls(
		AppModeHost.App("[GenerateMarkupExtensions] public class Strip : Grid { public System.Collections.IEnumerable? ItemsSource { get; set; } }"),
		("new Strip().ItemsSource(new List<int>())", "BindableLayoutExtensions"),
		("new Strip().ItemsSource(\"text\")", "BindableLayoutExtensions"));

	// With a method that takes object, a list would still bind to Markup's narrower ItemsSource(IEnumerable)
	[Test]
	public void ItemsSourceOfTypeObject_IsSkipped() => AppModeHost.AssertCalls(
		AppModeHost.App("[GenerateMarkupExtensions] public class Strip : Grid { public object? ItemsSource { get; set; } }"),
		("new Strip().ItemsSource(new List<string>())", "BindableLayoutExtensions"),
		("new Strip().ItemsSource(1)", null));

	[Test]
	public void NameCoveredForOneOfTwoControls_IsSkippedForBoth() => AppModeHost.AssertCalls(
		AppModeHost.App(
			"""
			public class Base1 : ContentView
			{
				public string Text { get; set; } = "";

				public int Count { get; set; }
			}

			[GenerateMarkupExtensions]
			public class Plain : Base1 { }

			[GenerateMarkupExtensions]
			public class Styled : Base1, IText
			{
				public Color TextColor { get; set; } = Colors.Black;

				public Microsoft.Maui.Font Font { get; set; }

				public double CharacterSpacing { get; set; }
			}
			"""),
		("new Plain().Text(\"a\")", null),
		("new Styled().Text(\"a\")", "ElementExtensions"),
		("new Plain().Count(1)", "Demo_Base1_MarkupExtensions"),
		("new Styled().Count(1)", "Demo_Base1_MarkupExtensions"));

	[Test]
	public void NarrowerParameterType_IsEmitted() => AppModeHost.AssertCalls(
		AppModeHost.App("[GenerateMarkupExtensions] public class Wrap : Grid { public IList<string>? ItemsSource { get; set; } }"),
		("new Wrap().ItemsSource(new List<string>())", "Demo_Wrap_MarkupExtensions"),
		("new Wrap().ItemsSource(null)", "Demo_Wrap_MarkupExtensions"),
		("new Wrap().ItemsSource(new Dictionary<int, int>())", "BindableLayoutExtensions"));

	[Test]
	public void HiddenMauiProperty_IsSkipped()
	{
		// Arrange
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Disclosure : ContentView
			{
				public new object? Content { get; set; }

				public new double HeightRequest { get; set; }

				public int Depth { get; set; }
			}
			""");

		// Act & Assert
		AppModeHost.AssertCalls(source,
			("new Disclosure().Content(new Label())", null),
			("new Disclosure().HeightRequest(1d)", null),
			("new Disclosure().Height(1)", "VisualElementExtensions"),
			("new Disclosure().Depth(1)", "Demo_Disclosure_MarkupExtensions"));
	}

	[Test]
	public void DelegateProperty_IsSkipped() => AssertOnlyMethod("Kept",
		"""
		[GenerateMarkupExtensions]
		public class Canvas : ContentView
		{
			public Action<int>? DrawAction { get; set; }

			public EventHandler? Handler2 { get; set; }

			public int Kept { get; set; }
		}
		""");

	[Test]
	public void PropertyNamedLikeAnEvent_IsSkipped() => AssertOnlyMethod("Kept",
		"""
		public class Switcher : ContentView
		{
			public event EventHandler? Flipped;
		}

		[GenerateMarkupExtensions]
		public class Lever : Switcher
		{
			public new bool Flipped { get; set; }

			public int Kept { get; set; }
		}
		""");

	[Test]
	public void PropertyNamedLikeAMethod_IsSkipped() => AssertOnlyMethod("Kept",
		"""
		public class Stopwatch : ContentView
		{
			public void Reset() { }
		}

		[GenerateMarkupExtensions]
		public class Countdown : Stopwatch
		{
			public new bool Reset { get; set; }

			public int Kept { get; set; }
		}
		""");

	[Test]
	public void ReadOnlyInitOnlyAndPrivateSetters_AreSkipped() => AssertOnlyMethod("Kept",
		"""
		public class Base1 : ContentView
		{
			public virtual int Overridden { get; }
		}

		[GenerateMarkupExtensions]
		public class Card : Base1
		{
			public int ReadOnly { get; }

			public int InitOnly { get; init; }

			public int PrivateSetter { get; private set; }

			public int InternalSetter { get; internal set; }

			public int ProtectedSetter { get; protected set; }

			public static int Shared { get; set; }

			internal int Internal { get; set; }

			public override int Overridden => 0;

			public int this[int index]
			{
				get => index;
				set { }
			}

			public int Kept { get; set; }
		}
		""");

	[Test]
	public void ObsoleteAndNeverBrowsableProperties_AreSkipped() => AssertOnlyMethod("Kept",
		"""
		[Obsolete("Gone", true)]
		public class Retired { }

		[GenerateMarkupExtensions]
		public class Card : ContentView
		{
			[Obsolete]
			public int Old { get; set; }

			[System.ComponentModel.EditorBrowsable(System.ComponentModel.EditorBrowsableState.Never)]
			public int Hidden { get; set; }

			public int Kept { get; set; }
		}
		""");

	[Test]
	public void ObsoleteBaseType_MembersAreSkipped() => AssertOnlyMethod("Kept",
		"""
		[Obsolete]
		public class OldBase : ContentView
		{
			public int Depth { get; set; }
		}

		#pragma warning disable CS0612
		[GenerateMarkupExtensions]
		public class Card : OldBase
		{
			public int Kept { get; set; }
		}
		""");

	[Test]
	public void MauiType_EmitsNothing() => AssertNothingIsEmitted(AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Button))]\n[assembly: GenerateMarkupExtensions(typeof(BindableObject))]"));

	[TestCase("[assembly: GenerateMarkupExtensions(typeof(Thickness))]")]
	[TestCase("[assembly: GenerateMarkupExtensions(typeof(int[]))]")]
	[TestCase("[assembly: GenerateMarkupExtensions(typeof(Demo.IShape2))]")]
	[TestCase("[assembly: GenerateMarkupExtensions(null!)]")]
	[TestCase("[assembly: GenerateMarkupExtensions]")]
	public void TypeThatIsNotAClass_EmitsNothing(string assemblyAttribute) => AssertNothingIsEmitted(AppModeHost.App("public interface IShape2 { int Sides { get; set; } }", assemblyAttribute));

	[Test]
	public void OpenGenericType_EmitsNothing() => AssertNothingIsEmitted(AppModeHost.App(
		"""
		public class DataGridBase<TRow> : ContentView
		{
			public double RowHeight { get; set; }
		}

		[GenerateMarkupExtensions]
		public class Card<T> : ContentView
		{
			public int Depth { get; set; }
		}
		""",
		"[assembly: GenerateMarkupExtensions(typeof(Demo.DataGridBase<>))]"));

	[Test]
	public void UnresolvedType_EmitsNothing()
	{
		// Arrange
		var compilation = AppModeHost.Compile(AppModeHost.App("", "[assembly: GenerateMarkupExtensions(typeof(Missing))]"));

		// Act
		var (_, result) = GeneratorTestHost.Run(compilation);

		// Assert
		Assert.That(AppModeHost.GetMarkupFiles(result), Is.Empty);
	}

	[Test]
	public void InaccessibleType_EmitsNothing() => AssertNothingIsEmitted(AppModeHost.App(
		"""
		public class Outer
		{
			[GenerateMarkupExtensions]
			private class Secret : ContentView
			{
				public int Depth { get; set; }
			}

			[GenerateMarkupExtensions]
			protected class Guarded : ContentView
			{
				public int Depth { get; set; }
			}
		}

		[GenerateMarkupExtensions]
		file class Local : ContentView
		{
			public int Depth { get; set; }
		}
		"""));

	[Test]
	public void ClassNestedInAGenericType_EmitsNothing() => AssertNothingIsEmitted(AppModeHost.App(
		"""
		public class Outer<T>
		{
			[GenerateMarkupExtensions]
			public class Inner : ContentView
			{
				public int Depth { get; set; }
			}
		}
		"""));

	// Both forms of the base give one class, whose constraint accepts both without a warning
	[TestCase("")]
	[TestCase("[GenerateMarkupExtensions] public class Invoices : DataGridBase<string> { }")]
	public void ClosedGenericBase_WithNullableArgument(string otherControl)
	{
		// Arrange
		var source = AppModeHost.App(
			$$"""
			public class DataGridBase<TRow> : ContentView
			{
				public TRow? Selected { get; set; }

				public TRow Current { get; set; } = default!;

				public double RowHeight { get; set; }
			}

			{{otherControl}}

			[GenerateMarkupExtensions]
			public class OrderGrid : DataGridBase<string?> { }
			""");
		const string className = "Demo_DataGridBase_x003C_string_x003E__MarkupExtensions";

		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files.Select(static file => file.HintName), Is.EqualTo(new[] { className + ".g.cs" }));
		AppModeHost.AssertCalls(source,
			("new OrderGrid().RowHeight(1)", className),
			("new OrderGrid().Selected(null)", className),
			("new OrderGrid().Current(null)", className),
			("new DataGridBase<string>().RowHeight(1)", className),
			("new DataGridBase<string?>().Selected(\"a\")", className));
	}

	[Test]
	public void LibraryWithInternalsVisibleTo_ClassIsNotEmittedAgain()
	{
		// Arrange
		var library = AppModeHost.CompileLibrary("UiLibrary", AppModeHost.Usings +
			"""
			[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("App")]
			[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]

			namespace UiLibrary;

			public class Gauge : ContentView
			{
				public double Level { get; set; }
			}
			""");
		var source = AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class SuperGauge : UiLibrary.Gauge
			{
				public int Ticks { get; set; }
			}
			""",
			"[assembly: GenerateMarkupExtensions(typeof(UiLibrary.Gauge))]");

		// Act
		var (_, result) = GeneratorTestHost.Run(AppModeHost.Compile(source, [library]));

		// Assert
		Assert.That(AppModeHost.GetMarkupFiles(result).Select(static file => file.HintName), Is.EqualTo(new[] { "Demo_SuperGauge_MarkupExtensions.g.cs" }));
		AppModeHost.AssertCalls(source, [library],
			("new UiLibrary.Gauge().Level(1)", "UiLibrary_Gauge_MarkupExtensions"),
			("new SuperGauge().Level(1)", "UiLibrary_Gauge_MarkupExtensions"),
			("new SuperGauge().Ticks(1)", "Demo_SuperGauge_MarkupExtensions"));
	}

	[Test]
	public void RepeatedAttributes_EmitOnce() => AppModeHost.AssertCalls(
		AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public partial class Card : ContentView
			{
				public int Depth { get; set; }
			}

			[GenerateMarkupExtensions]
			public partial class Card { }
			""",
			"[assembly: GenerateMarkupExtensions(typeof(Demo.Card))]\n[assembly: GenerateMarkupExtensions(typeof(Demo.Card))]"),
		("new Card().Depth(1)", "Demo_Card_MarkupExtensions"));

	// Without a suffix, the second file name would stop the generator
	[Test]
	public void NamesThatDifferOnlyByCase_GetTheirOwnFiles() => AppModeHost.AssertCalls(
		AppModeHost.App(
			"""
			[GenerateMarkupExtensions]
			public class Dial : ContentView
			{
				public int Depth { get; set; }
			}

			[GenerateMarkupExtensions]
			public class DIAL : ContentView
			{
				public int Depth { get; set; }
			}
			"""),
		("new DIAL().Depth(1)", "Demo_DIAL_MarkupExtensions"),
		("new Dial().Depth(1)", "Demo_Dial_MarkupExtensions_2"));

	[Test]
	public void LongTypeName_GetsAShorterFileName()
	{
		// Arrange
		var rowName = "Row" + new string('r', 150);
		var source = AppModeHost.App(
			$$"""
			public class {{rowName}} { }

			public class DataGridBase<TRow> : ContentView
			{
				public double RowHeight { get; set; }
			}

			[GenerateMarkupExtensions]
			public class OrderGrid : DataGridBase<{{rowName}}> { }
			""");

		// Act
		var files = Generate(source);

		// Assert
		Assert.That(files, Has.Count.EqualTo(1));
		Assert.That(files[0].HintName, Has.Length.LessThan(220));
		AppModeHost.AssertCalls(source, ("new OrderGrid().RowHeight(1)", $"Demo_DataGridBase_x003C_Demo_{rowName}_x003E__MarkupExtensions"));
	}

	const string textControlDeclaration =
		"""
		[GenerateMarkupExtensions]
		public class Avatar : ContentView, IText
		{
			public string Text { get; set; } = "";

			public Color TextColor { get; set; } = Colors.Black;

			public Microsoft.Maui.Font Font { get; set; }

			public double CharacterSpacing { get; set; }

			public double FontSize { get; set; }
		}
		""";

	static string TextControl => AppModeHost.App(textControlDeclaration);

	static IReadOnlyList<GeneratedSourceResult> Generate(string source)
	{
		var (output, result) = GeneratorTestHost.Run(AppModeHost.Compile(source));
		AppModeHost.AssertNoErrors(output);

		return AppModeHost.GetMarkupFiles(result);
	}

	static void AssertNothingIsEmitted(string source) => Assert.That(Generate(source), Is.Empty);

	static void AssertOnlyMethod(string methodName, string declarations)
	{
		// Act
		var files = Generate(AppModeHost.App(declarations));

		// Assert
		var methodNames = files.SelectMany(static file => file.SyntaxTree.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>())
			.Select(static method => method.Identifier.Text);
		Assert.That(methodNames, Is.EqualTo(new[] { methodName }));
	}
}
