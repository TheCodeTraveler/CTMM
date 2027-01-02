using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

static class TypedBindHost
{
	public const string Usings =
		"""
		using System;
		using System.Windows.Input;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;
		""";

	public static CSharpParseOptions ParseOptions { get; } = WithInterceptors(LanguageVersion.Preview, "InterceptorsNamespaces", InterceptorSupport.InterceptorsNamespace);

	public static CSharpParseOptions WithInterceptors(LanguageVersion languageVersion, string featureName, string namespaces) =>
		new CSharpParseOptions(languageVersion).WithFeatures([new(featureName, namespaces)]);

	// The text of a file is part of where an interceptor points, so line endings must not depend on the checkout
	public static SyntaxTree Parse(string source, string path, CSharpParseOptions? parseOptions = null) =>
		CSharpSyntaxTree.ParseText(source.ReplaceLineEndings("\n"), parseOptions ?? ParseOptions, path, System.Text.Encoding.UTF8);

	public static CSharpCompilation CreateCompilation(CSharpParseOptions? parseOptions, params (string Path, string Source)[] files) =>
		GeneratorTestHost.CreateCompilation("Cases", files.Select(file => Parse(file.Source, file.Path, parseOptions)));

	public static CSharpCompilation CreateDebugCompilation(string source)
	{
		var compilation = CreateCompilation(null, ("Cases.cs", source));

		return compilation.WithOptions(compilation.Options.WithOptimizationLevel(OptimizationLevel.Debug));
	}

	public static GeneratorDriver CreateDriver(CSharpParseOptions? parseOptions = null, params IEnumerable<ISourceGenerator> otherGenerators) => CSharpGeneratorDriver.Create(
		[new TypedBindGenerator().AsSourceGenerator(), .. otherGenerators],
		parseOptions: parseOptions ?? ParseOptions,
		driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

	// Only the sources of Markup's binding generator are returned
	public static (Compilation Output, IReadOnlyList<GeneratedSourceResult> Sources) Run(Compilation compilation, CSharpParseOptions? parseOptions = null, params IEnumerable<ISourceGenerator> otherGenerators)
	{
		var driver = CreateDriver(parseOptions, otherGenerators).RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
		var result = driver.GetRunResult().Results[0];

		using (Assert.EnterMultipleScope())
		{
			Assert.That(result.Exception, Is.Null);
			Assert.That(result.Diagnostics, Is.Empty);
		}

		return (output, result.GeneratedSources);
	}

	public static (Compilation Output, IReadOnlyList<GeneratedSourceResult> Sources) Run(string source, CSharpParseOptions? parseOptions = null) =>
		Run(CreateCompilation(parseOptions, ("Cases.cs", source)), parseOptions);

	public static string[] GetProblems(Compilation compilation) =>
	[
		.. compilation.GetDiagnostics()
			.Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
			.Select(static diagnostic => diagnostic.ToString())
	];

	public static int CountInterceptedCalls(IEnumerable<GeneratedSourceResult> sources) =>
		sources.Sum(static source => source.SourceText.ToString().Split("[global::System.Runtime.CompilerServices.InterceptsLocationAttribute(").Length - 1);

	// Runs the static parameterless methods of a class, in an assembly of their own
	public static Dictionary<string, string> Execute(Compilation compilation, string className = "Cases.All")
	{
		using var assemblyStream = new MemoryStream();
		var emitResult = compilation.Emit(assemblyStream);
		Assert.That(emitResult.Success, Is.True, string.Join(Environment.NewLine, emitResult.Diagnostics));

		assemblyStream.Position = 0;
		var loadContext = new AssemblyLoadContext(name: null, isCollectible: true);
		try
		{
			var cases = loadContext.LoadFromStream(assemblyStream).GetType(className, throwOnError: true)
				?? throw new InvalidOperationException($"No {className}");

			return cases.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
				.ToDictionary(static method => method.Name, static method => (string)(method.Invoke(null, null) ?? "null"));
		}
		finally
		{
			loadContext.Unload();
		}
	}
}