using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.WriteBackTestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingWriteBackCodeFixTests
{
	const string passSetter = TypedBindingWriteBackCodeFixProvider.PassSetterEquivalenceKey;
	const string useOneWay = TypedBindingWriteBackCodeFixProvider.UseOneWayEquivalenceKey;

	[TestCase(
		"""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { });""",
		"""new Label().Bind(Label.TextProperty, static (string text) => text);""")]
	[TestCase(
		"""new Label().Bind({|#0:static (string text) => text|}, setter: static (string text, string? value) => { });""",
		"""new Label().Bind(static (string text) => text);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { });""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { }, BindingMode.TwoWay);""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, null, BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|}, convertBack: static (string? text) => text!, setter: static (text, value) => { }, convert: static text => text!);""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, convert: static text => text!, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Label().Bind(Label.TextProperty, {|#0:static text => text|}, static (string text, string? value) => { });""",
		"""new Label().Bind(Label.TextProperty, static (string text) => text);""")]
	public async Task CodeFix_ItemItselfWithSetter_RemovesIt(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), ItemItself(), Create(fixedCall));
	}

	[TestCase("BindingMode.TwoWay")]
	[TestCase("BindingMode.OneWayToSource")]
	public async Task CodeFix_ItemItselfWithAModeThatWritesBack_ChangesItToOneWay(string mode)
	{
		// Arrange
		var code = Create($$"""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, mode: {{mode}});""");

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), Create("new Label().Bind(Label.TextProperty, static (string text) => text, mode: BindingMode.OneWay);"));
	}

	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|});""",
		"""new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|});""",
		"""new Entry().Bind(static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, null, BindingMode.TwoWay);""",
		"""new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, null, BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(mode: BindingMode.OneWayToSource, getter: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, targetProperty: Entry.TextProperty);""",
		"""new Entry().Bind(mode: BindingMode.OneWay, getter: static (ReadOnlyViewModel vm) => vm.Name, targetProperty: Entry.TextProperty);""")]
	[TestCase(
		"""new Label().BindTapGesture({|#0:static (ReadOnlyViewModel vm) => vm.Command|}, mode: BindingMode.TwoWay);""",
		"""new Label().BindTapGesture(static (ReadOnlyViewModel vm) => vm.Command, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Label().BindSwipeGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay);""",
		"""new Label().BindSwipeGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static (ReadOnlyViewModel vm) => vm.Name, parameterBindingMode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Button().BindCommand({|#0:static (ReadOnlyViewModel vm) => vm.Command|}, commandBindingMode: BindingMode.TwoWay, parameterGetter: static (ReadOnlyViewModel vm) => vm);""",
		"""new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, commandBindingMode: BindingMode.OneWay, parameterGetter: static (ReadOnlyViewModel vm) => vm);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $"{count}");""",
		"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Count, convert: static (int count) => $"{count}", mode: BindingMode.OneWay);""")]
	[TestCase(
		"""TypedBindingExtensions.Bind(new Entry(), Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});""",
		"""TypedBindingExtensions.Bind(new Entry(), Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);""")]
	public async Task CodeFix_CantWriteBack_UsesOneWay(string call, string fixedCall)
	{
		// Act & Assert
		await VerifyCodeFixAsync(Create(call), WriteBack(), Create(fixedCall));
	}

	[Test]
	public async Task CodeFix_ArgumentsOnTheirOwnLinesWithComments_KeepsThem()
	{
		// Arrange
		var code = Create(
			"""
			new Entry()
						.Bind(
							Entry.TextProperty, // the box
							{|#0:static (ReadOnlyViewModel vm) => vm.Name|} // read only
						)
						.Bind(Entry.PlaceholderProperty, static (ReadOnlyViewModel vm) => vm.Name /* hint */);
			""");
		var fixedCode = Create(
			"""
			new Entry()
						.Bind(
							Entry.TextProperty, // the box
							static (ReadOnlyViewModel vm) => vm.Name, // read only
							mode: BindingMode.OneWay
						)
						.Bind(Entry.PlaceholderProperty, static (ReadOnlyViewModel vm) => vm.Name /* hint */);
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_SetterOnItsOwnLine_RemovesTheLine()
	{
		// Arrange
		var code = Create(
			"""
			new Label().Bind(
							Label.TextProperty,
							{|#0:static (string text) => text|},
							static (text, value) => { });
			""");
		var fixedCode = Create(
			"""
			new Label().Bind(
							Label.TextProperty,
							static (string text) => text);
			""");

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), fixedCode);
	}

	[TestCase("string Name", "vm.Name", "static (vm, value) => { if (value is not null) vm.Name = value; }")]
	[TestCase("string? Name", "vm.Name", "static (vm, value) => vm.Name = value")]
	[TestCase("bool Name", "vm.Name", "static (vm, value) => vm.Name = value")]
	[TestCase("ViewModel? Child", "vm.Child!.Text", "static (vm, value) => { if (value is not null) vm.Child?.Text = value; }")]
	public async Task CodeFix_PrivateSetterBoundInItsOwnClass_PassesASetterFirst(string member, string getter, string setter)
	{
		// Arrange
		var property = member.StartsWith("bool", StringComparison.Ordinal) ? "CheckBox.IsCheckedProperty" : "Entry.TextProperty";

		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public {{member}} { get; private set; } = default!;
				public string Text { get; private set; } = string.Empty;

				void Create() => new {{property.Split('.')[0]}}().Bind({{property}}, {{arguments}});
			}
			""");

		var code = Source($$"""{|#0:static (ViewModel vm) => {{getter}}|}""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Source($"static (ViewModel vm) => {getter}, setter: {setter}"));
	}

	[TestCase("vm")]
	[TestCase("value")]
	public async Task CodeFix_PrivateSetterBoundInItsOwnClass_CanAlsoUseOneWay(string parameter)
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		var getter = $"static (ViewModel {parameter}) => {parameter}.Name";

		// Act & Assert
		await VerifyCodeFixAsync(Source($$"""{|#0:{{getter}}|}"""), WriteBack(), Source($"{getter}, mode: BindingMode.OneWay"), useOneWay);
	}

	[TestCase("CheckBox? box = new(); box?.Bind(CheckBox.IsCheckedProperty, ", "{|#0:static (ViewModel vm) => vm.Name|}", "static (ViewModel vm) => vm.Name, setter: static (vm, value) => vm.Name = value", ");")]
	[TestCase("System.Linq.Expressions.Expression<Func<ViewModel, bool>> getName = static vm => vm.Name; new CheckBox().Bind(CheckBox.IsCheckedProperty, ", "{|#0:getName|}", "getName, setter: static (vm, value) => vm.Name = value", ");")]
	public async Task CodeFix_OwnClassCallThatIsNotGenerated_PassesASetter(string start, string getter, string fixedArguments, string end)
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public bool Name { get; private set; }

				void Create()
				{
					{{start}}{{arguments}}{{end}}
				}
			}
			""");

		// Act & Assert
		await VerifyCodeFixAsync(Source(getter), WriteBack(), Source(fixedArguments));
	}

	[Test]
	public async Task CodeFix_HandlersOverloadWithoutASetter_PassesOne()
	{
		// Arrange
		const string handlers = "[(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]";
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, {{handlers}});""");
		var fixedCode = Create($$"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Name, {{handlers}}, setter: static (vm, value) => { if (value is not null) vm.Name = value; });""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_ParameterGetterWithoutParameterHandlers_UsesOneWayBecauseASetterWouldThrow()
	{
		// Arrange
		const string command = "static (WritableViewModel vm) => vm.Child.Command, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Child))]";
		var code = Create($$"""new Button().BindCommand({{command}}, parameterGetter: {|#0:static (WritableViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay);""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	[Test]
	public async Task CodeFix_PassSetterWithReorderedNamedArguments_AddsItAfterTheGetter()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind({{arguments}});
			}
			""");

		var code = Source("mode: BindingMode.TwoWay, getter: {|#0:static (ViewModel vm) => vm.Name|}, targetProperty: Entry.TextProperty");
		var fixedCode = Source("mode: BindingMode.TwoWay, getter: static (ViewModel vm) => vm.Name, setter: static (vm, value) => vm.Name = value, targetProperty: Entry.TextProperty");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_PrivateSetterBoundOutsideItsClass_OffersNoSetter()
	{
		// Arrange
		var code = Create("""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.PrivateName|});""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	// The testing library also runs Fix All in the document, the project and the solution.
	[Test]
	public async Task CodeFix_TwoBindingsOfOneCallAndAnotherCall_FixesAll()
	{
		// Arrange
		var code = Create(
			"""
			new Button().BindCommand({|#0:static (ReadOnlyViewModel vm) => vm.Command|}, commandBindingMode: BindingMode.TwoWay, parameterGetter: {|#1:static (ReadOnlyViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay);
					new Entry().Bind({|#2:static (ReadOnlyViewModel vm) => vm.Name|});
			""");
		var fixedCode = Create(
			"""
			new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, commandBindingMode: BindingMode.OneWay, parameterGetter: static (ReadOnlyViewModel vm) => vm.Name, parameterBindingMode: BindingMode.OneWay);
					new Entry().Bind(static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneWay);
			""");
		DiagnosticResult[] expected =
		[
			new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(0),
			new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(1),
			new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(2)
		];

		// Act & Assert
		await VerifyCodeFixAsync(code, expected, fixedCode);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	public async Task CodeFix_InTurkicCultures_EmitsTheSameCode(string culture)
	{
		// Arrange
		var previousCulture = Thread.CurrentThread.CurrentCulture;
		var previousUICulture = Thread.CurrentThread.CurrentUICulture;
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(culture);

		try
		{
			string Source(string arguments) => CreateClass(
				$$"""
				public class ViewModel
				{
					public string? Title { get; private set; }

					void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
				}
				""");

			const string getter = "static (ViewModel i) => i.Title";

			// Act & Assert
			await VerifyCodeFixAsync(Source($$"""{|#0:{{getter}}|}"""), WriteBack(), Source($"{getter}, setter: static (i, value) => i.Title = value"));
		}
		finally
		{
			Thread.CurrentThread.CurrentCulture = previousCulture;
			Thread.CurrentThread.CurrentUICulture = previousUICulture;
		}
	}

	// Where the separators and comments go, for a setter added before another argument.
	[TestCase(
		"""
		static (ViewModel p) => p.Name, // private
					stringFormat: "{0}");
		""",
		"""
		static (ViewModel p) => p.Name, // private
					setter: static (p, value) => p.Name = value,
					stringFormat: "{0}");
		""")]
	[TestCase(
		"""
		static (ViewModel p) => p.Name, stringFormat: "{0}");
		""",
		"""
		static (ViewModel p) => p.Name, setter: static (p, value) => p.Name = value, stringFormat: "{0}");
		""")]
	[TestCase(
		"""
		static (ViewModel p) => p.Name,
					// the format
					// of the name
					stringFormat: "{0}");
		""",
		"""
		static (ViewModel p) => p.Name,
					setter: static (p, value) => p.Name = value,
					// the format
					// of the name
					stringFormat: "{0}");
		""")]
	public async Task CodeFix_PassSetterBeforeAnotherArgument_KeepsCommentsAndLines(string arguments, string fixedArguments)
	{
		// Arrange
		string Source(string getterAndRest) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(
						Entry.TextProperty,
						{{getterAndRest}}
			}
			""");

		var code = Source(arguments.Replace("static (ViewModel p) => p.Name", "{|#0:static (ViewModel p) => p.Name|}", StringComparison.Ordinal));

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Source(fixedArguments), passSetter);
	}

	[Test]
	public async Task CodeFix_PassSetterAfterAGetterOnTheLineOfTheCall_IndentsItLikeTheNextArgument()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}}
						source: this);
			}
			""");

		var code = Source("{|#0:static (ViewModel p) => p.Name|}, // the query");
		var fixedCode = Source("static (ViewModel p) => p.Name, // the query\n\t\t\tsetter: static (p, value) => p.Name = value,");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode.ReplaceLineEndings(), passSetter);
	}

	[TestCase("\n")]
	[TestCase("\r\n")]
	public async Task CodeFix_UseOneWayInAFileWithItsOwnLineEnds_KeepsThem(string lineEnd)
	{
		// Arrange
		var code = Create(
			"""
			new Entry().Bind(
							Entry.TextProperty,
							{|#0:static (ReadOnlyViewModel vm) => vm.Name|});
			""").ReplaceLineEndings(lineEnd);
		var fixedCode = Create(
			"""
			new Entry().Bind(
							Entry.TextProperty,
							static (ReadOnlyViewModel vm) => vm.Name,
							mode: BindingMode.OneWay);
			""").ReplaceLineEndings(lineEnd);

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_RemovedSetterWithACommentAfterItsComma_PassesNull()
	{
		// Arrange
		string Source(string setter) => Create(
			$$"""
			new Label().Bind(
							Label.TextProperty,
							{{setter}}, // TODO: write back
							stringFormat: "{0}");
			""");

		var code = Source("{|#0:static (string text) => text|},\n\t\t\t\tsetter: static (text, value) => { }").ReplaceLineEndings();
		var fixedCode = Source("static (string text) => text,\n\t\t\t\tsetter: null").ReplaceLineEndings();

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), fixedCode);
	}

	[Test]
	public async Task CodeFix_BlockCommentBeforeTheClosingParenthesis_KeepsASpaceAfterIt()
	{
		// Arrange
		var code = Create("""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|} /* why */);""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), Create("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, /* why */ mode: BindingMode.OneWay);"));
	}

	[Test]
	public async Task CodeFix_ObjectGetterOverAPrivateSetter_PassesASetterThatChecksTheType()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string Name { get; private set; } = string.Empty;

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		var code = Source("{|#0:static (ViewModel vm) => (object?)vm.Name|}");
		var fixedCode = Source("static (ViewModel vm) => (object?)vm.Name, setter: static (vm, value) => { if (value is string typedValue) vm.Name = typedValue; }");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, passSetter);
	}

	[Test]
	public async Task CodeFix_EnumReadAsANumber_PassesASetterThatCastsItBack()
	{
		// Arrange
		var code = Create("new Picker().Bind({|#0:static (WritableViewModel vm) => (int)vm.Day|});");
		var fixedCode = Create("new Picker().Bind(static (WritableViewModel vm) => (int)vm.Day, setter: static (vm, value) => vm.Day = (DayOfWeek)value);");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[TestCase("vm.Child?.Name", "vm.Child?.Name")]
	[TestCase("vm.Child?.Child.Name", "vm.Child?.Child.Name")]
	[TestCase("vm.Child?.Child?.Name", "vm.Child?.Child?.Name")]
	public async Task CodeFix_HandlersGetterThatSkipsANullOwner_PassesASetterThatSkipsItToo(string getter, string target)
	{
		// Arrange
		const string handlers = "[(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Child))]";
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => {{getter}}|}, {{handlers}});""");
		var fixedCode = Create($$"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => {{getter}}, {{handlers}}, setter: static (vm, value) => { if (value is not null) {{target}} = value; });""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_HandlersGetterThatSkipsANullOwnerWithARelativeSource_PassesASetterAndKeepsTheSource()
	{
		// Arrange
		const string handlers = "[(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Child))]";
		const string source = "source: Relative.AncestorBindingContext<WritableViewModel>()";
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Child?.Name|}, {{handlers}}, {{source}});""");
		var fixedCode = Create($$"""new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Child?.Name, {{handlers}}, setter: static (vm, value) => { if (value is not null) vm.Child?.Name = value; }, {{source}});""");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode);
	}

	[Test]
	public async Task CodeFix_PrivateSetterOfAGetOnlyObject_PassesASetter()
	{
		// Arrange
		static string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public ViewModel Child => this;
				public string? Name { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		// Act & Assert
		await VerifyCodeFixAsync(Source("{|#0:static (ViewModel vm) => vm.Child.Name|}"), WriteBack(), Source("static (ViewModel vm) => vm.Child.Name, setter: static (vm, value) => vm.Child.Name = value"));
	}

	[Test]
	public async Task CodeFix_ProtectedSetterReadThroughTheBaseType_OffersNoSetter()
	{
		// Arrange
		var code = CreateClass(
			"""
			public class BaseViewModel
			{
				public string? Name { get; protected set; }
			}

			public class ViewModel : BaseViewModel
			{
				void Create() => new Entry().Bind(Entry.TextProperty, {|#0:static (BaseViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	[Test]
	public async Task CodeFix_PropertyNamedLikeAKeyword_EscapesItInTheSetter()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class ViewModel
			{
				public string? @class { get; private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {{arguments}});
			}
			""");

		var code = Source("{|#0:static (ViewModel vm) => vm.@class|}");
		var fixedCode = Source("static (ViewModel vm) => vm.@class, setter: static (vm, value) => vm.@class = value");

		// Act & Assert
		await VerifyCodeFixAsync(code, WriteBack(), fixedCode, passSetter);
	}

	[Test]
	public async Task CodeFix_SetterThatWouldAddAWarning_IsNotOffered()
	{
		// Arrange
		var code = CreateClass(
			"""
			public class ViewModel
			{
				public string? Name { get; [Obsolete("Use Rename")] private set; }

				void Create() => new Entry().Bind(Entry.TextProperty, {|#0:static (ViewModel vm) => vm.Name|});
			}
			""");

		// Act & Assert
		await VerifyNoCodeFixAsync(code, passSetter, WriteBack());
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new Slider().Bind(Slider.ValueProperty, {0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new Slider().Bind({0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new Stepper().Bind({0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new CollectionView().Bind(CollectionView.SelectedItemProperty, {0}, mode: BindingMode.Default);", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new DatePicker().Bind(DatePicker.IsOpenProperty, {0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new TimePicker().Bind(TimePicker.IsOpenProperty, {0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new Picker().Bind(Picker.IsOpenProperty, {0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new SearchHandler().Bind(SearchHandler.QueryProperty, {0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	[TestCase("new CarouselView().Bind(CarouselView.PositionProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new CarouselView().Bind(CarouselView.CurrentItemProperty, {0});", "Only read with mode: BindingMode.OneWay")]
	[TestCase("new VerticalStackLayout().Bind(RadioButtonGroup.SelectedValueProperty, {0});", "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)")]
	public async Task CodeFix_UseOneWay_TitleSaysWhenTheControlKeepsAnEdit(string callFormat, string title)
	{
		// Arrange
		const string getter = "static (ReadOnlyViewModel vm) => vm.Name";
		var call = callFormat.Replace("{0}", "{|#0:" + getter + "|}", StringComparison.Ordinal);
		var fixedCall = callFormat.Replace("{0}", getter, StringComparison.Ordinal);
		fixedCall = fixedCall.Contains("mode: BindingMode.Default", StringComparison.Ordinal)
			? fixedCall.Replace("BindingMode.Default", "BindingMode.OneWay", StringComparison.Ordinal)
			: fixedCall.Replace(");", ", mode: BindingMode.OneWay);", StringComparison.Ordinal);

		// Act & Assert
		await VerifyCodeFixTitleAsync(Create(call), WriteBack(), Create(fixedCall), useOneWay, title);
	}

	[Test]
	public async Task CodeFix_UseOneWayOnAControlDerivedFromStepper_TitleSaysItKeepsAnEdit()
	{
		// Arrange
		string Source(string arguments) => CreateClass(
			$$"""
			public class QuantityStepper : Microsoft.Maui.Controls.Stepper;

			public class Views
			{
				void Create() => new QuantityStepper().Bind({{arguments}});
			}
			""");

		const string getter = "static (ReadOnlyViewModel vm) => vm.Name";

		// Act & Assert
		await VerifyCodeFixTitleAsync(Source($$"""{|#0:{{getter}}|}"""), WriteBack(), Source($"{getter}, mode: BindingMode.OneWay"), useOneWay, "Only read with mode: BindingMode.OneWay (after an edit, the control no longer shows the source's next value)");
	}

	[Test]
	public async Task CodeFix_RemovedSetterWithACommentInItsBody_PassesNull()
	{
		// Arrange
		var code = Create("""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, setter: static (text, value) => { /* TODO: write back */ });""");

		// Act & Assert
		await VerifyCodeFixAsync(code, ItemItself(), Create("new Label().Bind(Label.TextProperty, static (string text) => text, setter: null);"));
	}

	static DiagnosticResult ItemItself() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.ItemItselfDiagnosticId, DiagnosticSeverity.Error).WithLocation(0);

	static DiagnosticResult WriteBack() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.WriteBackDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);
}