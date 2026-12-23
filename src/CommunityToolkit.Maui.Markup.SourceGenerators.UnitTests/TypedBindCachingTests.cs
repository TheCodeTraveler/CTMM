using Microsoft.CodeAnalysis;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindCachingTests
{
	const string pageFileName = "Page.cs";
	const string otherPageFileName = "OtherPage.cs";
	const string viewModelFileName = "ViewModel.cs";

	static readonly string pageSource = CreatePage("Page", "new Label().Bind(Label.TextProperty, static (ViewModel vm) => vm.Item.Name)");
	static readonly string otherPageSource = CreatePage("OtherPage", "new Entry().Bind(Entry.TextProperty, static (ViewModel vm) => vm.Item.Name)");
	static readonly string viewModelSource = TypedBindHost.Usings +
		"""

		namespace Cases;

		public class Item { public string Name { get; set; } = ""; }

		public class ViewModel
		{
			public Item Item { get; } = new();

			public int Count() => 1;
		}
		""";

	[Test]
	public void EditInAViewModelsMethod_ReEmitsNothing()
	{
		// Arrange
		var edit = viewModelSource.Replace("=> 1", "=> 2", StringComparison.Ordinal);

		// Act
		var result = RunBeforeAndAfter(viewModelFileName, edit);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(GetReasons(result, TypedBindGenerator.CallsStepName), Has.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
			Assert.That(GetReasons(result, TypedBindGenerator.FilesStepName), Has.All.AnyOf(IncrementalStepRunReason.Cached, IncrementalStepRunReason.Unchanged));
		}
	}

	[Test]
	public void EditInAFileWithBinds_ReEmitsThatFileOnly()
	{
		// Arrange
		var edit = "// Moves every call\n" + pageSource;

		// Act
		var result = RunBeforeAndAfter(pageFileName, edit);

		// Assert
		Assert.That(
			GetReasons(result, TypedBindGenerator.FilesStepName),
			Is.EquivalentTo(new[] { IncrementalStepRunReason.Modified, IncrementalStepRunReason.Cached }).Or.EquivalentTo(new[] { IncrementalStepRunReason.Modified, IncrementalStepRunReason.Unchanged }));
	}

	static string CreatePage(string className, string call) => TypedBindHost.Usings +
		$$"""

		namespace Cases;

		public class {{className}}
		{
			public View Build() => {{call}};
		}
		""";

	static GeneratorRunResult RunBeforeAndAfter(string editedFileName, string editedSource)
	{
		var compilation = TypedBindHost.CreateCompilation(null, (pageFileName, pageSource), (otherPageFileName, otherPageSource), (viewModelFileName, viewModelSource));
		var driver = TypedBindHost.CreateDriver().RunGenerators(compilation);

		var editedTree = compilation.SyntaxTrees.Single(tree => tree.FilePath == editedFileName);
		var editedCompilation = compilation.ReplaceSyntaxTree(editedTree, TypedBindHost.Parse(editedSource, editedFileName));

		return driver.RunGenerators(editedCompilation).GetRunResult().Results.Single();
	}

	static IEnumerable<IncrementalStepRunReason> GetReasons(GeneratorRunResult result, string stepName) =>
		result.TrackedSteps[stepName].SelectMany(static step => step.Outputs).Select(static output => output.Reason);
}