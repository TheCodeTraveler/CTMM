using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeCodeFixProvider>;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.TestSources;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

[TestFixture]
public class RelativeSourceAnalyzerTests
{
	[TestCase("Relative.AncestorBindingContext<CompanyViewModel>()")]
	[TestCase("Relative.AncestorBindingContext<CompanyViewModel>(2)")]
	[TestCase("new RelativeBindingSource(RelativeBindingSourceMode.FindAncestorBindingContext, typeof(CompanyViewModel))")]
	[TestCase("company")]
	public async Task Bind_SourceThatIsNotTheBindingContext_ReportsNothing(string source)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Button Create(PersonViewModel person, CompanyViewModel company) => new Button { BindingContext = person }
					.Bind(Button.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {{source}})
					.BindCommand(static (CompanyViewModel vm) => vm.SaveCommand!, source: {{source}})
					.BindTapGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: {{source}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[TestCase("null")]
	[TestCase("default")]
	[TestCase("default(CompanyViewModel)")]
	public async Task Bind_NullSource_ReportsError(string source)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name, source: {{source}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "PersonViewModel", "set on this Label"));
	}

	// These are null too, but the analyzer only reads literals; the run-time check still throws
	[TestCase("null!")]
	[TestCase("(CompanyViewModel?)null")]
	[TestCase("noSource")]
	public async Task Bind_NullSourceThatIsNotALiteral_ReportsNothing(string source)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Label Create(PersonViewModel person, CompanyViewModel? noSource = null) => new Label { BindingContext = person }
					.Bind(Label.TextProperty, static (CompanyViewModel vm) => vm.Name, source: {{source}});
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	[Test]
	public async Task Bind_ViewGetter_AdvisesAncestor()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:ContentPage|} page) => page.Title);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "ContentPage", "PersonViewModel", "set on this Label", "source", "Relative.Ancestor<ContentPage>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[Test]
	public async Task Bind_ViewModelGetter_AdvisesAncestorBindingContext()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				Label Create(PersonViewModel person) => new Label { BindingContext = {|#1:person|} }
					.Bind(Label.TextProperty, static ({|#0:CompanyViewModel|} vm) => vm.Name);
			}
			""";

		var expected = Diagnostic().WithLocation(0).WithLocation(1)
			.WithArguments("Bind getter", "CompanyViewModel", "PersonViewModel", "set on this Label", "source", "Relative.AncestorBindingContext<CompanyViewModel>()");

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), expected);
	}

	[Test]
	public async Task BindCommand_AncestorSourceInItemTemplate_ChecksOnlyTheParameterAgainstTheItem()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = {|#1:person.Stories|},
						ItemTemplate = new DataTemplate(() => new Button()
							.BindCommand(static (PersonViewModel vm) => vm.SaveCommand!, source: Relative.AncestorBindingContext<PersonViewModel>(), parameterGetter: static ({|#0:CompanyViewModel|} vm) => vm.Name))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), CreateExpectedDiagnostic("CompanyViewModel", "StoryModel", "an item of the CollectionView's ItemsSource", "BindCommand parameterGetter", "parameterSource"));
	}

	[Test]
	public async Task BindBindingContext_FromAnAncestor_LeavesTheChildrenUnproven()
	{
		// Arrange
		const string code =
			"""
			class Views
			{
				View Create(PersonViewModel person) => new ContentView
				{
					Content = new CollectionView
					{
						ItemsSource = person.Stories,
						ItemTemplate = new DataTemplate(() => new Grid
						{
							Children = { new Label().Bind(Label.TextProperty, static (Address address) => address.Street) }
						}.Bind(BindableObject.BindingContextProperty, static (PersonViewModel vm) => vm.Address, source: Relative.AncestorBindingContext<PersonViewModel>()))
					}
				};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code));
	}

	// A wrong source leaves only the overloads with a string path, so the compiler points at the lambda, as it did before BindingSource
	[TestCase("CS1660", ".Bind(Label.TextProperty, static (CompanyViewModel vm) {|#0:=>|} vm.Name, source: person)")]
	[TestCase("CS1660", ".Bind(Label.TextProperty, static (CompanyViewModel vm) {|#0:=>|} vm.Name, source: \"Name\")")]
	[TestCase("CS1660", ".BindCommand(static (CompanyViewModel vm) {|#0:=>|} vm.SaveCommand!, source: person)")]
	[TestCase("CS1503", ".BindCommand(static (CompanyViewModel vm) => vm.SaveCommand!, parameterGetter: static (PersonViewModel vm) => vm.Name, parameterSource: {|#0:company|})")]
	[TestCase("CS1503", ".BindTapGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: {|#0:person|})")]
	[TestCase("CS1503", ".BindSwipeGesture(static (CompanyViewModel vm) => vm.SaveCommand!, source: {|#0:BindingMode.OneWay|})")]
	public async Task SourceOfAnotherType_DoesNotCompile(string compilerError, string call)
	{
		// Arrange
		var code =
			$$"""
			class Views
			{
				Button Create(PersonViewModel person, CompanyViewModel company) => new Button()
					{{call}};
			}
			""";

		// Act & Assert
		await VerifyAnalyzerAsync(CreateSource(code), DiagnosticResult.CompilerError(compilerError).WithLocation(0));
	}
}