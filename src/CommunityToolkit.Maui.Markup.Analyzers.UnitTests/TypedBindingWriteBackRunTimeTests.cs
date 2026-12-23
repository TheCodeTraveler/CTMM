using System.Reflection;
using System.Runtime.Loader;
using CommunityToolkit.Maui.Markup.UnitTests.Mocks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.Maui.Controls;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

/// <summary>Runs each binding and analyzes its code: the analyzer must report exactly the bindings whose edits never reach the view model.</summary>
[TestFixture]
public class TypedBindingWriteBackRunTimeTests
{
	const string source =
		"""
		#nullable enable
		using System;
		using CommunityToolkit.Maui.Markup;
		using Microsoft.Maui.Controls;

		public enum Kind { None, Seven = 7 }

		public struct Box { public string Text { get; set; } }

		public interface IReadName { string Name { get; } }

		public interface INamed { string Name { get; set; } }

		public class Base
		{
			public virtual string Overridden { get; set; } = "";
			public string Hidden { get; set; } = "";
		}

		public class Model : Base, IReadName, INamed
		{
			public override string Overridden => base.Overridden;
			public new string Hidden { get; } = "";
			public string Name { get; set; } = "";
			public string PrivateSet { get; private set; } = "";
			private string Hidden1 { get; set; } = "";
			public string InternalSet { get; internal set; } = "";
			public string ProtectedInternalSet { get; protected internal set; } = "";
			public string ProtectedSet { get; protected set; } = "";
			public string PrivateProtectedSet { get; private protected set; } = "";
			internal string InternalPrivateSet { get; private set; } = "";
			public string Init { get; init; } = "";
			public string GetOnly { get; } = "";
			public readonly string ReadOnlyField = "";
			public string Field = "";
			public Box Box { get; set; }
			public Box FrozenBox { get; }
			public Box BoxField;
			public Model? Child { get; set; }
			public Base GetOnlyOwner { get; } = new();
			public int Number { get; set; }
			public int? MaybeNumber { get; set; }
			public double Real { get; set; }
			public decimal Money { get; set; }
			public float Single { get; set; }
			public long Big { get; set; }
			public Kind Kind { get; set; }
			public object? Anything { get; set; }
			public (string Text, int Count) Pair { get; set; }

			public static bool PrivateSetInItsOwnClass()
			{
				var model = new Model();
				var entry = new Entry { BindingContext = model }.Bind(Entry.TextProperty, static (Model m) => m.PrivateSet);
				entry.Text = "7";
				return model.PrivateSet == "7";
			}

			public static bool PrivatePropertyInItsOwnClass()
			{
				var model = new Model();
				var entry = new Entry { BindingContext = model }.Bind(Entry.TextProperty, static (Model m) => m.Hidden1);
				entry.Text = "7";
				return model.Hidden1 == "7";
			}
		}

		public static class Cases
		{
			static bool Edit<T>(Func<Entry, Entry> bind, T model, Func<T, object?> read) where T : class
			{
				var entry = bind(new Entry { BindingContext = model });
				var before = read(model);
				entry.Text = "7";
				return !Equals(read(model), before);
			}

			public static bool Public() => Edit(e => e.Bind(Entry.TextProperty, static (Model m) => m.Name), new Model(), m => m.Name);
			public static bool InternalSet() => Edit(e => e.Bind(static (Model m) => m.InternalSet), new Model(), m => m.InternalSet);
			public static bool ProtectedInternalSet() => Edit(e => e.Bind(static (Model m) => m.ProtectedInternalSet), new Model(), m => m.ProtectedInternalSet);
			public static bool ProtectedSet() => Edit(e => e.Bind(static (Model m) => m.ProtectedSet), new Model(), m => m.ProtectedSet);
			public static bool PrivateProtectedSet() => Edit(e => e.Bind(static (Model m) => m.PrivateProtectedSet), new Model(), m => m.PrivateProtectedSet);
			public static bool InternalPrivateSet() => Edit(e => e.Bind(static (Model m) => m.InternalPrivateSet), new Model(), m => m.InternalPrivateSet);
			public static bool PrivateSetOutside() => Edit(e => e.Bind(static (Model m) => m.PrivateSet), new Model(), m => m.PrivateSet);
			public static bool Init() => Edit(e => e.Bind(static (Model m) => m.Init), new Model(), m => m.Init);
			public static bool GetOnly() => Edit(e => e.Bind(static (Model m) => m.GetOnly), new Model(), m => m.GetOnly);
			public static bool ReadOnlyField() => Edit(e => e.Bind(static (Model m) => m.ReadOnlyField), new Model(), m => m.ReadOnlyField);
			public static bool Field() => Edit(e => e.Bind(static (Model m) => m.Field), new Model(), m => m.Field);
			public static bool Overridden() => Edit(e => e.Bind(static (Model m) => m.Overridden), new Model(), m => m.Overridden);
			public static bool Hidden() => Edit(e => e.Bind(static (Model m) => m.Hidden), new Model(), m => m.Hidden);
			public static bool BaseHidden() => Edit(e => e.Bind(static (Model m) => ((Base)m).Hidden), new Model(), m => ((Base)m).Hidden);
			public static bool ReadOnlyInterface() => Edit(e => e.Bind(static (IReadName m) => m.Name), (IReadName)new Model(), m => m.Name);
			public static bool WritableInterface() => Edit(e => e.Bind(static (INamed m) => m.Name), (INamed)new Model(), m => m.Name);
			public static bool StructProperty() => Edit(e => e.Bind(static (Model m) => m.Box.Text), new Model(), m => m.Box.Text);
			public static bool FrozenStruct() => Edit(e => e.Bind(static (Model m) => m.FrozenBox.Text), new Model(), m => m.FrozenBox.Text);
			public static bool StructField() => Edit(e => e.Bind(static (Model m) => m.BoxField.Text), new Model(), m => m.BoxField.Text);
			public static bool Nested() => Edit(e => e.Bind(static (Model m) => m.Child!.Name), new Model { Child = new() }, m => m.Child!.Name);
			public static bool NestedGetOnlyOwner() => Edit(e => e.Bind(static (Model m) => m.GetOnlyOwner.Hidden), new Model(), m => m.GetOnlyOwner.Hidden);
			public static bool NestedPrivateOwner() => Edit(e => e.Bind(static (Model m) => m.Child!.GetOnly), new Model { Child = new() }, m => m.Child!.GetOnly);
			public static bool Number() => Edit(e => e.Bind(static (Model m) => m.Number), new Model(), m => m.Number);
			public static bool NumberAsDouble() => Edit(e => e.Bind(static (Model m) => (double)m.Number), new Model(), m => m.Number);
			public static bool NumberAsNullable() => Edit(e => e.Bind(static (Model m) => (int?)m.Number), new Model(), m => m.Number);
			public static bool MaybeNumber() => Edit(e => e.Bind(static (Model m) => m.MaybeNumber), new Model(), m => m.MaybeNumber);
			public static bool MaybeNumberValue() => Edit(e => e.Bind(static (Model m) => m.MaybeNumber!.Value), new Model { MaybeNumber = 1 }, m => m.MaybeNumber);
			public static bool RealAsInt() => Edit(e => e.Bind(static (Model m) => (int)m.Real), new Model(), m => m.Real);
			public static bool MoneyAsDouble() => Edit(e => e.Bind(static (Model m) => (double)m.Money), new Model(), m => m.Money);
			public static bool SingleAsDouble() => Edit(e => e.Bind(static (Model m) => (double)m.Single), new Model(), m => m.Single);
			public static bool BigAsInt() => Edit(e => e.Bind(static (Model m) => (int)m.Big), new Model(), m => m.Big);
			public static bool EnumAsInt() => Edit(e => e.Bind(static (Model m) => (int)m.Kind), new Model(), m => m.Kind);
			public static bool ObjectAsString() => Edit(e => e.Bind(static (Model m) => (string?)m.Anything), new Model(), m => m.Anything);
			public static bool Tuple() => Edit(e => e.Bind(static (Model m) => m.Pair.Text), new Model(), m => m.Pair.Text);
			public static bool Captured()
			{
				var captured = new Model();
				return Edit(e => e.Bind(Entry.TextProperty, (Model _) => captured.Name), new Model(), m => captured.Name);
			}

			public static bool Handlers() => Edit(e => e.Bind(Entry.TextProperty, static (Model m) => m.Name, [(static (Model m) => m, nameof(Model.Name))]), new Model(), m => m.Name);
			public static bool HandlersWithSetter() => Edit(e => e.Bind(Entry.TextProperty, static (Model m) => m.Name, [(static (Model m) => m, nameof(Model.Name))], static (m, text) => m.Name = text ?? ""), new Model(), m => m.Name);
			public static bool SetterPassed() => Edit(e => e.Bind(static (Model m) => m.GetOnly, static (m, text) => m.Name = text ?? ""), new Model(), m => m.Name);
			public static bool ConvertOnly() => Edit(e => e.Bind(static (Model m) => m.Number, convert: static (int number) => $"{number}"), new Model(), m => m.Number);
			public static bool ConvertOnlyWithSetter() => Edit(e => e.Bind(static (Model m) => m.Number, static (m, number) => m.Number = number, convert: static (int number) => $"{number}"), new Model(), m => m.Number);
			public static bool ConvertBoth() => Edit(e => e.Bind(static (Model m) => m.Number, convert: static (int number) => $"{number}", convertBack: static text => int.Parse(text!)), new Model(), m => m.Number);
			public static bool OneWayToSource() => Edit(e => e.Bind(static (Model m) => m.Name, mode: BindingMode.OneWayToSource), new Model(), m => m.Name);
			public static bool OneWayToSourceGetOnly() => Edit(e => e.Bind(static (Model m) => m.GetOnly, mode: BindingMode.OneWayToSource), new Model(), m => m.GetOnly);
		}
		""";

	// Below .NET 5 a project declares IsExternalInit itself, so its init setters name another type than .NET's.
	const string ownIsExternalInit = "namespace System.Runtime.CompilerServices { static class IsExternalInit; }";

	[TestCase("WriteBackCases", "")]
	[TestCase("WriteBackCasesWithOwnIsExternalInit", ownIsExternalInit)]
	public async Task Bind_EveryCase_IsReportedExactlyWhenItsEditIsLost(string assemblyName, string additionalSource)
	{
		// Arrange
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Select(static path => MetadataReference.CreateFromFile(path));
		var compilation = CSharpCompilation.Create(
			assemblyName,
			[
				CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.CurrentContext.CancellationToken),
				CSharpSyntaxTree.ParseText(additionalSource, cancellationToken: TestContext.CurrentContext.CancellationToken)
			],
			references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		using var assemblyStream = new MemoryStream();
		var emitResult = compilation.Emit(assemblyStream, cancellationToken: TestContext.CurrentContext.CancellationToken);
		Assert.That(emitResult.Success, Is.True, () => string.Join(Environment.NewLine, emitResult.Diagnostics));

		// Act
		var reported = await GetReportedMethods(compilation);

		assemblyStream.Position = 0;
		var edits = RunEdits(AssemblyLoadContext.Default.LoadFromStream(assemblyStream), "Cases", "Model");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(edits.Where(static edit => !edit.IsWritten).Select(static edit => edit.Name), Is.EquivalentTo(reported));
			Assert.That(edits, Has.Count.GreaterThan(40));
			Assert.That(reported, Has.Count.GreaterThan(10));
		});
	}

	const string coreSource =
		"""
		namespace Core;

		public class CoreModel
		{
			public string PublicSet { get; set; } = "";
			public string InternalSet { get; internal set; } = "";
			public string PrivateSet { get; private set; } = "";
			public string GetOnly { get; } = "";
			public string Computed => GetOnly;
			public string Init { get; init; } = "";
		}

		public record CoreRecord(string Name);
		""";

	const string coreCasesSource =
		"""
		using System;
		using CommunityToolkit.Maui.Markup;
		using Core;
		using Microsoft.Maui.Controls;

		public static class CoreCases
		{
			static bool Edit<T>(Func<Entry, Entry> bind, T model, Func<T, string> read) where T : class
			{
				bind(new Entry { BindingContext = model }).Text = "7";
				return read(model) == "7";
			}

			public static bool PublicSet() => Edit(e => e.Bind(static (CoreModel m) => m.PublicSet), new CoreModel(), m => m.PublicSet);
			public static bool InternalSet() => Edit(e => e.Bind(static (CoreModel m) => m.InternalSet), new CoreModel(), m => m.InternalSet);
			public static bool PrivateSet() => Edit(e => e.Bind(static (CoreModel m) => m.PrivateSet), new CoreModel(), m => m.PrivateSet);
			public static bool GetOnly() => Edit(e => e.Bind(static (CoreModel m) => m.GetOnly), new CoreModel(), m => m.GetOnly);
			public static bool Computed() => Edit(e => e.Bind(static (CoreModel m) => m.Computed), new CoreModel(), m => m.Computed);
			public static bool Init() => Edit(e => e.Bind(static (CoreModel m) => m.Init), new CoreModel(), m => m.Init);
			public static bool Record() => Edit(e => e.Bind(static (CoreRecord m) => m.Name), new CoreRecord(""), m => m.Name);
		}
		""";

	// A view model often lives in its own project, whose private and internal setters the build hides from the analyzer.
	[TestCase("CoreWithDotNetsIsExternalInit", "")]
	[TestCase("CoreWithOwnIsExternalInit", ownIsExternalInit)]
	public async Task Bind_ViewModelOfAReferencedProject_IsReportedWhenItsEditIsLostOrTheBuildCantTell(string coreName, string additionalSource)
	{
		// Arrange
		DispatcherProvider.SetCurrent(new MockDispatcherProvider());
		var cancellationToken = TestContext.CurrentContext.CancellationToken;
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
			.Split(Path.PathSeparator)
			.Select(static path => MetadataReference.CreateFromFile(path))
			.ToList();
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable);
		var core = CSharpCompilation.Create(
			coreName,
			[CSharpSyntaxTree.ParseText(coreSource, cancellationToken: cancellationToken), CSharpSyntaxTree.ParseText(additionalSource, cancellationToken: cancellationToken)],
			references,
			options);

		using var coreReferenceStream = new MemoryStream();
		using var coreStream = new MemoryStream();
		core.Emit(coreReferenceStream, options: new EmitOptions(metadataOnly: true, includePrivateMembers: false), cancellationToken: cancellationToken);
		core.Emit(coreStream, cancellationToken: cancellationToken);

		var app = CSharpCompilation.Create(
			coreName + "App",
			[CSharpSyntaxTree.ParseText(coreCasesSource, cancellationToken: cancellationToken)],
			[.. references, MetadataReference.CreateFromImage(coreReferenceStream.ToArray())],
			options);

		using var appStream = new MemoryStream();
		var emitResult = app.Emit(appStream, cancellationToken: cancellationToken);
		Assert.That(emitResult.Success, Is.True, () => string.Join(Environment.NewLine, emitResult.Diagnostics));

		// Act
		var reported = await GetReportedMethods(app);

		coreStream.Position = 0;
		appStream.Position = 0;
		var loadContext = new AssemblyLoadContext(coreName);
		loadContext.LoadFromStream(coreStream);
		var edits = RunEdits(loadContext.LoadFromStream(appStream), "CoreCases");

		// Assert
		Assert.Multiple(() =>
		{
			Assert.That(edits.Where(static edit => edit.IsWritten).Select(static edit => edit.Name), Is.EquivalentTo(new[] { "PublicSet", "InternalSet" }));
			Assert.That(reported, Is.EquivalentTo(edits.Select(static edit => edit.Name).Except(["PublicSet"])));
		});
	}

	static async Task<HashSet<string>> GetReportedMethods(CSharpCompilation compilation)
	{
		var diagnostics = await compilation
			.WithAnalyzers([new TypedBindingWriteBackAnalyzer()])
			.GetAnalyzerDiagnosticsAsync(TestContext.CurrentContext.CancellationToken);

		return diagnostics
			.Select(static diagnostic => diagnostic.Location.SourceTree!.GetRoot().FindNode(diagnostic.Location.SourceSpan).FirstAncestorOrSelf<MethodDeclarationSyntax>()!.Identifier.ValueText)
			.ToHashSet(StringComparer.Ordinal);
	}

	static List<(string Name, bool IsWritten)> RunEdits(Assembly assembly, params string[] typeNames)
		=> [.. typeNames
			.SelectMany(typeName => assembly.GetType(typeName)!.GetMethods(BindingFlags.Public | BindingFlags.Static))
			.Where(static method => method.ReturnType == typeof(bool) && method.GetParameters().Length is 0)
			.Select(static method => (method.Name, (bool)method.Invoke(null, null)!))];
}