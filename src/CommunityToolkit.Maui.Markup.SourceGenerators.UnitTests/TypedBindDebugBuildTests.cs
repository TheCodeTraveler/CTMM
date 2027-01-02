using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindDebugBuildTests
{
	const string ownSetterCall = "new Entry().BindTwoWay(Entry.TextProperty, static (Page page) => page.Search, source: this);";
	const string ownSetterCallWithConverters = "new Entry().BindTwoWay(Entry.TextProperty, static (Page page) => page.Count, static count => $\"{count}\", static text => 1, source: this);";

	[Test]
	public void AppWithoutBinds_GetsOneMethodForEachBindTwoWay()
	{
		// Act
		var (output, sources) = TypedBindHost.Run(TypedBindHost.CreateDebugCompilation("class Page;"));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources.Select(static source => source.HintName), Is.EqualTo(["TypedBinds.g.cs"]));
			Assert.That(GetMethodNames(sources), Is.EqualTo(["BindTwoWay0", "BindTwoWay1", "BindTwoWay2"]));
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.Zero);
		}
	}

	[TestCase("", ownSetterCall, 1, TestName = "Edit_AddsTheFirstOwnSetter_KeepsTheGeneratedMethods")]
	[TestCase(ownSetterCall, "", 0, TestName = "Edit_DeletesTheLastOwnSetter_KeepsTheGeneratedMethods")]
	[TestCase($"{ownSetterCall}\n{ownSetterCallWithConverters}", $"{ownSetterCallWithConverters}\n{ownSetterCall}", 2, TestName = "Edit_SwapsTwoOwnSetters_KeepsTheGeneratedMethods")]
	[TestCase(ownSetterCall, "new Entry().BindTwoWay(static (Page page) => page.Search, source: this);", 1, TestName = "Edit_TakesAnotherOverload_KeepsTheGeneratedMethods")]
	[TestCase(ownSetterCall, ownSetterCallWithConverters, 1, TestName = "Edit_AddsConverters_KeepsTheGeneratedMethods")]
	[TestCase(ownSetterCall, "new Entry().BindTwoWay(Entry.TextProperty, static (Page page) => page.Place.Name, source: this);", 1, TestName = "Edit_TakesAnOwnSetterThroughAStruct_KeepsTheGeneratedMethods")]
	[TestCase("", "new Label().Bind(Label.TextProperty, static (Page page) => page.Address.Street, source: this);", 0, TestName = "Edit_AddsAGetterThroughAnotherObject_KeepsTheGeneratedMethods")]
	public void Edit_KeepsTheGeneratedMethods(string before, string after, int expectedInterceptedCalls)
	{
		// Arrange
		var (_, sourcesBefore) = TypedBindHost.Run(TypedBindHost.CreateDebugCompilation(CreatePage(before)));

		// Act
		var (output, sources) = TypedBindHost.Run(TypedBindHost.CreateDebugCompilation(CreatePage(after)));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(GetTextWithoutCalls(sources), Is.EqualTo(GetTextWithoutCalls(sourcesBefore)));
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(expectedInterceptedCalls));
		}
	}

	[Test]
	public void SixRepresentativeCalls_OnlyThePrivateSetterIsIntercepted()
	{
		// Arrange
		var compilation = TypedBindHost.CreateDebugCompilation(TypedBindSources.SixCalls);
		var (output, sources) = TypedBindHost.Run(compilation);

		// Act
		var runTime = TypedBindHost.Execute(compilation);
		var generated = TypedBindHost.Execute(output);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(1));
			Assert.That(runTime["OwnSetter"], Is.EqualTo("s"));
			Assert.That(generated["OwnSetter"], Is.EqualTo("z"));
			Assert.That(generated.Where(static result => result.Key is not "OwnSetter"), Is.EquivalentTo(runTime.Where(static result => result.Key is not "OwnSetter")));
		}
	}

	// A generator never sees what another generator adds, so binds in such code have to work without generated getters and setters
	[TestCase(nameof(TypedBindSources.SixCalls))]
	[TestCase(nameof(TypedBindSources.Shapes))]
	[TestCase(nameof(TypedBindSources.Statements))]
	public void CallsThatAnotherGeneratorCopied_CompileAndKeepTheRunTimePath(string sourceName)
	{
		// Arrange
		var compilation = TypedBindHost.CreateDebugCompilation(GetSource(sourceName));

		// Act
		var output = RunWithCopy(compilation, static source => source);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.Execute(output, "Copied.All"), Is.EquivalentTo(TypedBindHost.Execute(compilation)));
		}
	}

	[TestCase(nameof(TypedBindSources.SixCalls))]
	[TestCase(nameof(TypedBindSources.Statements))]
	public void OwnSetterThatAnotherGeneratorCopiedInAGeneratedGetter_IsWritten(string sourceName)
	{
		// Arrange
		const string lambda = "static (ProfilePage page) => page.Search";
		const string wrappedLambda = $"new GeneratedGetter<ProfilePage, string> {{ IsSetterAccessible = true }}.WrapGetter<Func<ProfilePage, string>>({lambda})";
		var compilation = TypedBindHost.CreateDebugCompilation(GetSource(sourceName));

		// Act
		var output = RunWithCopy(compilation, static source => source.Replace(lambda, wrappedLambda, StringComparison.Ordinal));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.Execute(output)["OwnSetter"], Is.EqualTo("z"));
			Assert.That(TypedBindHost.Execute(output, "Copied.All")["OwnSetter"], Is.EqualTo("z"));
		}
	}

	static string GetSource(string sourceName) => sourceName switch
	{
		nameof(TypedBindSources.SixCalls) => TypedBindSources.SixCalls,
		nameof(TypedBindSources.Shapes) => TypedBindSources.Shapes,
		nameof(TypedBindSources.Statements) => TypedBindSources.Statements,
		_ => throw new ArgumentOutOfRangeException(nameof(sourceName), sourceName, null)
	};

	static string CreatePage(string statement) => TypedBindHost.Usings +
		$$"""

		namespace Cases;

		public class Address { public string Street { get; set; } = ""; }

		public struct Place { public string? Name { get; set; } }

		public class Page : ContentPage
		{
			public Page()
			{
				{{statement}}
			}

			public string Search { get; private set; } = "";

			public int Count { get; private set; }

			public Place Place { get; private set; }

			Address Address { get; } = new();
		}
		""";

	static string[] GetMethodNames(IEnumerable<GeneratedSourceResult> sources) =>
	[
		.. sources.SelectMany(static source => source.SyntaxTree.GetRoot().DescendantNodes())
			.OfType<MethodDeclarationSyntax>()
			.Select(static method => method.Identifier.ValueText)
	];

	static string GetTextWithoutCalls(IEnumerable<GeneratedSourceResult> sources) =>
		string.Join('\n', sources.Single().SourceText.ToString().Split('\n').Where(static line => !line.Contains("[global::System.Runtime.CompilerServices.InterceptsLocationAttribute(", StringComparison.Ordinal)));

	static Compilation RunWithCopy(Compilation compilation, Func<string, string> changeCopy)
	{
		CSharpGeneratorDriver.Create([new TypedBindGenerator().AsSourceGenerator(), new CopyGenerator(changeCopy).AsSourceGenerator()], parseOptions: TypedBindHost.ParseOptions)
			.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);

		return output;
	}

	sealed class CopyGenerator(Func<string, string> changeCopy) : IIncrementalGenerator
	{
		public void Initialize(IncrementalGeneratorInitializationContext context) =>
			context.RegisterSourceOutput(context.CompilationProvider, (output, compilation) =>
				output.AddSource("Copy.g.cs", "#nullable enable\n" + changeCopy(compilation.SyntaxTrees.Single().ToString()).Replace("namespace Cases;", "namespace Copied;", StringComparison.Ordinal)));
	}
}