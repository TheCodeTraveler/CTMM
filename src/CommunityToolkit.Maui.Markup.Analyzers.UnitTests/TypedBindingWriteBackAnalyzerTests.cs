using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.WriteBackTestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class TypedBindingWriteBackAnalyzerTests
{
	[Test]
	public void SupportedDiagnostics_WriteBackAnalyzer_AreAnErrorForTheItemItselfAndAWarningOtherwise()
	{
		// Arrange
		var analyzer = new TypedBindingWriteBackAnalyzer();

		// Act
		var severities = analyzer.SupportedDiagnostics.Select(static descriptor => (descriptor.Id, descriptor.DefaultSeverity)).Distinct().ToList();

		// Assert
		Assert.That(severities, Is.EquivalentTo([("MCTM008", DiagnosticSeverity.Error), ("MCTM010", DiagnosticSeverity.Warning)]));
	}

	[TestCase("BindingMode.TwoWay", "the control only shows the value")]
	[TestCase("BindingMode.OneWayToSource", "the binding does nothing")]
	public async Task Bind_GetterReturnsTheItemInAModeThatWritesBack_ReportsMCTM008(string mode, string effect)
	{
		// Arrange
		var code = Create($$"""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, mode: {{mode}});""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, ItemItself().WithArguments("Bind getter", effect, "mode"));
	}

	[TestCase("new Label().Bind(Label.TextProperty, static (string text) => text);")]
	[TestCase("new Label().Bind(static (string text) => text);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (string text) => text, mode: BindingMode.OneWay);")]
	[TestCase("new Label().Bind(Label.TextProperty, static (ReadOnlyViewModel vm) => vm.Name);")]
	[TestCase("new Label().Bind(static (ReadOnlyViewModel vm) => vm.Name, mode: BindingMode.OneTime);")]
	[TestCase("new Entry().Bind(Entry.PlaceholderProperty, static (ReadOnlyViewModel vm) => vm.Name);")]
	[TestCase("new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static (ReadOnlyViewModel vm) => vm);")]
	[TestCase("new Label().BindTapGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static (ReadOnlyViewModel vm) => vm);")]
	public async Task Bind_OnlyReadsTheValue_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	// These end in an element or contain logic, so Markup throws for them at run time, whatever the mode.
	[TestCase("static (ReadOnlyViewModel vm) => vm.Names[0]")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Array[0]")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Lookup[\"key\"]")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Name + \"!\"")]
	[TestCase("static (ReadOnlyViewModel vm) => vm.Name.Trim()")]
	[TestCase("static (ReadOnlyViewModel vm) => \"text\"")]
	[TestCase("static (ReadOnlyViewModel vm) => ReadOnlyViewModel.Constant")]
	public async Task Bind_GetterThatThrowsAtRunTime_ReportsNothing(string getter)
	{
		// Arrange
		var code = Create($"new Entry().Bind(Entry.TextProperty, {getter});");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.Name);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.InternalName);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.ProtectedInternalName);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.Field);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.Child.Name);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.Fixed.Name);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.Point.Label);")]
	[TestCase("new Entry().Bind(static (WritableViewModel vm) => vm.Pair.Name);")]
	[TestCase("new Slider().Bind(static (WritableViewModel vm) => vm.Count);")]
	[TestCase("new Slider().Bind(static (WritableViewModel vm) => (double)vm.Count);")]
	[TestCase("new Slider().Bind(static (WritableViewModel vm) => vm.Price);")]
	[TestCase("new Slider().Bind(static (WritableViewModel vm) => (float)vm.Price);")]
	[TestCase("new CollectionView().Bind(CollectionView.SelectedItemProperty, static (WritableViewModel vm) => vm.Child);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, static (vm, text) => { });")]
	public async Task Bind_GetterThatMarkupCanWrite_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("vm.Name")]
	[TestCase("vm.Initialized")]
	[TestCase("vm.ReadOnlyField")]
	[TestCase("vm.PrivateName")]
	[TestCase("vm.Frozen.Label")]
	[TestCase("vm.Date!.Value")]
	public async Task Bind_GetterThatMarkupCantWrite_ReportsMCTM010(string member)
	{
		// Arrange
		var code = Create($$"""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => {{member}}|});""");

		// Act & Assert
		await VerifyAnalyzerAsync(code, WriteBack());
	}

	[TestCase("new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|});")]
	[TestCase("new DatePicker().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Started.Date|});")]
	[TestCase("(Captured.IsOn ? new Entry() : null)?.Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|});")]
	[TestCase("new AppEntry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|});")]
	[TestCase("new Switch().Bind({|#0:static (ReadOnlyViewModel vm) => vm.IsOn|});")]
	[TestCase("new VerticalStackLayout().Bind(RadioButtonGroup.SelectedValueProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, mode: BindingMode.Default);")]
	[TestCase("new Label().Bind(Label.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, mode: BindingMode.TwoWay);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:(ReadOnlyViewModel _) => Captured.Name|});")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel _) => ReadOnlyViewModel.Shared|});")]
	[TestCase("new Label().BindTapGesture({|#0:static (ReadOnlyViewModel vm) => vm.Command|}, mode: BindingMode.TwoWay);")]
	[TestCase("new Label().BindSwipeGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay);")]
	[TestCase("new Button().BindCommand({|#0:static (ReadOnlyViewModel vm) => vm.Command|}, mode: BindingMode.OneWayToSource);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, [(static (ReadOnlyViewModel vm) => vm, nameof(ReadOnlyViewModel.Name))]);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name + vm.Name|}, [(static (ReadOnlyViewModel vm) => vm, nameof(ReadOnlyViewModel.Name))]);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, static (vm, count) => vm.Count = count, convert: static count => $\"{count}\");")]
	[TestCase("new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $\"{count}\");")]
	public async Task Bind_WritesBackAndCant_ReportsMCTM010(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, WriteBack());
	}

	[TestCase("const string title = \"title\"; new Entry().Bind(Entry.TextProperty, (ReadOnlyViewModel _) => title);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, getName, handlers);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Count, convert: static (int count) => $\"{count}\", convertBack: static text => 0);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (WritableViewModel vm) => vm.Count, convert: maybeConvert);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, mode: GetMode());")]
	[TestCase("new AppControl().Bind(AppControl.TextProperty, static (ReadOnlyViewModel vm) => vm.Name);")]
	[TestCase("new Label().BindTapGesture((ReadOnlyViewModel _) => Captured.Command, mode: BindingMode.TwoWay);")]
	[TestCase("new Entry().Bind(Entry.TextProperty, (ReadOnlyViewModel _) => Captured.Name, static (vm, text) => { });")]
	public async Task Bind_CodeDoesNotShowThatItCantWriteBack_ReportsNothing(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("DefaultBindableProperties.Register<AppEntry>(AppEntry.PlaceholderProperty);")]
	[TestCase("DefaultBindableProperties.Register(AppEntry.PlaceholderProperty);")]
	[TestCase("static BindableProperty GetProperty() => AppEntry.PlaceholderProperty; DefaultBindableProperties.Register(GetProperty());")]
	public async Task Bind_AppRegistersAnotherDefaultProperty_ReportsNothing(string registration)
	{
		// Arrange
		var code = Create($$"""
			{{registration}}
			new AppEntry().Bind(static (ReadOnlyViewModel vm) => vm.Name);
			""");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	// A read-only property can't be bound OneWay, and there is no setter to suggest, so no fix exists.
	[TestCase("vm.IsOn")]
	[TestCase("vm.PrivateName")]
	public async Task Bind_ReadOnlyPropertyAndNothingToWrite_ReportsNothing(string member)
	{
		// Arrange
		var code = Create($"new Entry().Bind(VisualElement.IsFocusedProperty, static (ReadOnlyViewModel vm) => {member}, mode: BindingMode.OneWayToSource);");

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	const string library =
		"""
		namespace Library
		{
			public class LibraryViewModel
			{
				public string PublicSet { get; set; } = string.Empty;
				public string ProtectedInternalSet { get; protected internal set; } = string.Empty;
				public string GetOnly { get; } = string.Empty;
				public string PrivateSet { get; private set; } = string.Empty;
				public string InternalSet { get; internal set; } = string.Empty;
				public string Init { get; init; } = string.Empty;
			}
		}
		""";

	// Markup may still write the internal setter, which the build can't see, so the message says "may".
	[TestCase("GetOnly", "the build sees no setter of LibraryViewModel.GetOnly that your code can use, so the control may only show the value.")]
	[TestCase("PrivateSet", "the build sees no setter of LibraryViewModel.PrivateSet that your code can use, so the control may only show the value.")]
	[TestCase("InternalSet", "the build sees no setter of LibraryViewModel.InternalSet that your code can use, so the control may only show the value.")]
	[TestCase("Init", "Markup can't write to LibraryViewModel.Init, so the control only shows the value.")]
	public async Task Bind_PropertyOfAReferencedProjectWithoutAUsableSetter_ReportsTheSameInTheBuildAndTheEditor(string property, string message)
	{
		// Arrange
		var code = Create($"new Entry().Bind({{|#0:static (Library.LibraryViewModel vm) => vm.{property}|}});");
		var expected = WriteBack().WithMessage($"This binding should write back, but {message} To write back, pass a setter. To only read, use mode: BindingMode.OneWay.");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library, expected);
		await VerifyAnalyzerWithReferencedProjectAsync(code, library, expected);
	}

	[TestCase("Relative.AncestorBindingContext<Library.LibraryViewModel>()")]
	[TestCase("new Library.LibraryViewModel()")]
	public async Task Bind_InternalSetterOfAReferencedProjectThroughASource_SaysTheControlMayOnlyShowTheValue(string source)
	{
		// Arrange
		var code = Create($"new Entry().Bind({{|#0:static (Library.LibraryViewModel vm) => vm.InternalSet|}}, source: {source});");
		var expected = WriteBack().WithMessage("This binding should write back, but the build sees no setter of LibraryViewModel.InternalSet that your code can use, so the control may only show the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay.");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library, expected);
		await VerifyAnalyzerWithReferencedProjectAsync(code, library, expected);
	}

	[TestCase("PublicSet")]
	[TestCase("ProtectedInternalSet")]
	public async Task Bind_PropertyOfAReferencedProjectThatMarkupCanWrite_ReportsNothing(string property)
	{
		// Arrange
		var code = Create($"new Entry().Bind(static (Library.LibraryViewModel vm) => vm.{property});");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library);
		await VerifyAnalyzerWithReferencedProjectAsync(code, library);
	}

	[TestCase("new Grid().Bind(VisualElement.WidthProperty, {|#0:static (WritableViewModel vm) => vm.Price|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Price))]);")]
	[TestCase("new Grid().Bind(VisualElement.WidthProperty, {|#0:static (WritableViewModel vm) => vm.Price|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Price))], mode: BindingMode.OneWayToSource);")]
	public async Task Bind_ReadOnlyMauiPropertyWithoutASetter_ReportsTheSameInDefaultAndExplicitMode(string call)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, WriteBack().WithMessage("This binding should write back, but there is no setter, which the overloads with handlers need, so the binding does nothing. To write back, pass a setter."));
	}

	[Test]
	public async Task Bind_HundredBindingsThatWriteBack_ReportsNothing()
	{
		// Arrange
		var code = Create(string.Join(Environment.NewLine, Enumerable.Repeat("new Entry().Bind(static (WritableViewModel vm) => vm.Child.Name);", 100)));

		// Act & Assert
		await VerifyAnalyzerAsync(code);
	}

	[TestCase("tr-TR")]
	[TestCase("az-Latn-AZ")]
	[TestCase("de-DE")]
	public async Task Bind_ReportsInEveryCulture_WithTheSameMessage(string culture)
	{
		// Arrange
		var previousCulture = Thread.CurrentThread.CurrentCulture;
		var previousUICulture = Thread.CurrentThread.CurrentUICulture;
		Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = new(culture);

		try
		{
			var code = Create("""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|});""");

			// Act & Assert
			await VerifyAnalyzerAsync(code, WriteBack().WithMessage("This binding should write back, but Markup can't write to ReadOnlyViewModel.Name, so the control only shows the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay."));
		}
		finally
		{
			Thread.CurrentThread.CurrentCulture = previousCulture;
			Thread.CurrentThread.CurrentUICulture = previousUICulture;
		}
	}

	[TestCase(
		"new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|}, mode: BindingMode.OneWayToSource);",
		"Markup can't write to ReadOnlyViewModel.Name, so the binding does nothing. To write back, pass a setter. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Date!.Value|});",
		"Markup can't write to ReadOnlyViewModel.Date.Value, so the control only shows the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Picker().Bind({|#0:static (WritableViewModel vm) => (int)vm.Day|});",
		"the getter converts WritableViewModel.Day to another type, which Markup can't undo, so the control only shows the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:(ReadOnlyViewModel _) => Captured.Name|});",
		"Markup can't write to ReadOnlyViewModel.Name, so the control only shows the value. To write back, read the value from the getter's parameter. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"var name = Captured.Name; new Entry().Bind(Entry.TextProperty, {|#0:(ReadOnlyViewModel _) => name|});",
		"Markup can't write to what the getter reads, so the control only shows the value. To write back, read the value from the getter's parameter. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:(ReadOnlyViewModel _) => Captured.Name|}, convert: static (string? name) => name);",
		"Markup can't write to ReadOnlyViewModel.Name and there is a convert without a convertBack, so the control only shows the value. To write back, read the value from the getter's parameter and pass a convertBack. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, convert: static (string? name) => name);",
		"Markup can't write to ReadOnlyViewModel.Name and there is a convert without a convertBack, so the control only shows the value. To write back, pass a setter and a convertBack. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, convert: static (int count) => $\"{count}\");",
		"there is a convert and no convertBack, so the control only shows the value. To write back, pass a convertBack. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Name|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Name))]);",
		"there is no setter, which the overloads with handlers need, so the control only shows the value. To write back, pass a setter. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:static (WritableViewModel vm) => vm.Count|}, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Count))], convert: static (int count) => $\"{count}\");",
		"there is a convert, and neither a setter nor a convertBack, so the control only shows the value. To write back, pass a setter and a convertBack. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Button().BindCommand(static (WritableViewModel vm) => vm.Command, [(static (WritableViewModel vm) => vm, nameof(WritableViewModel.Command))], parameterGetter: {|#0:static (WritableViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay);",
		"there is no setter, which the overloads with handlers need, so the control only shows the value. To write back, pass a parameterSetter and parameterHandlers. To only read, use parameterBindingMode: BindingMode.OneWay.")]
	[TestCase(
		"new Entry().Bind(Entry.TextProperty, {|#0:static (string text) => text|});",
		"the getter returns the item itself, which nothing can write back, so the control only shows the value. To only read, use mode: BindingMode.OneWay.")]
	[TestCase(
		"new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay);",
		"Markup can't write to ReadOnlyViewModel.Name, so the control only shows the value. To write back, pass a parameterSetter. To only read, use parameterBindingMode: BindingMode.OneWay.")]
	public async Task Bind_CantWriteBack_SaysWhyAndHowToWriteBack(string call, string message)
	{
		// Arrange
		var code = Create(call);

		// Act & Assert
		await VerifyAnalyzerAsync(code, WriteBack().WithMessage("This binding should write back, but " + message));
	}

	[Test]
	public async Task Bind_ConvertOverAPropertyOfAReferencedAssembly_AsksForASetterOnlyIfNeeded()
	{
		// Arrange
		var code = Create("new Entry().Bind({|#0:static (Library.LibraryViewModel vm) => vm.InternalSet|}, convert: static (string? name) => name);");

		// Act & Assert
		await VerifyAnalyzerWithReferencedAssemblyAsync(code, library, WriteBack().WithMessage("This binding should write back, but there is a convert and no convertBack, so the control only shows the value. To write back, pass a convertBack, and a setter if what the getter reads can't be written. To only read, use mode: BindingMode.OneWay."));
	}

	static DiagnosticResult ItemItself() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.ItemItselfDiagnosticId, DiagnosticSeverity.Error).WithLocation(0);

	static DiagnosticResult WriteBack() => new DiagnosticResult(TypedBindingWriteBackAnalyzer.WriteBackDiagnosticId, DiagnosticSeverity.Warning).WithLocation(0);
}