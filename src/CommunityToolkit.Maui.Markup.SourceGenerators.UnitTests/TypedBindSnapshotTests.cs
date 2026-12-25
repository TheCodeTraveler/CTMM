using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NUnit.Framework;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

[TestFixture]
class TypedBindSnapshotTests
{
	// One call of every method that has an expression getter, apart from the obsolete ones
	static readonly string everyMethodSource = TypedBindHost.Usings +
		"""

		namespace Cases;

		public class Item { public string Name { get; set; } = ""; public ICommand Save { get; } = new Command(() => { }); }

		public class Model { public Item Item { get; } = new(); }

		sealed class Converter : IValueConverter
		{
			public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;

			public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
		}

		public static class Calls
		{
			public static void Make(Model model)
			{
				new Button().BindCommand(static (Model m) => m.Item.Save);
				new Button().BindCommand(static (Model m) => m.Item.Save, parameterGetter: static (Model m) => m.Item.Name);
				new Label().Bind(static (Model m) => m.Item.Name);
				new Label().Bind(static (Model m) => m.Item.Name, convert: static (string? name) => name);
				new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name);
				new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name, convert: static (string? name) => name);
				new Label().Bind<Label, Model, string, string>(Label.TextProperty, static (Model m) => m.Item.Name, converter: new Converter());
				new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name, convert: static (string? name, int count) => name, converterParameter: 1);
				new Label().Bind<Label, Model, string, int, string>(Label.TextProperty, static (Model m) => m.Item.Name, converter: new Converter(), converterParameter: 1);
				new Entry().BindTwoWay(static (Model m) => m.Item.Name);
				new Entry().BindTwoWay(Entry.TextProperty, static (Model m) => m.Item.Name);
				new Entry().BindTwoWay(Entry.TextProperty, static (Model m) => m.Item.Name, convert: static (string? name) => name ?? "", convertBack: static (string? text) => text ?? "");
				new Label().BindSwipeGesture(static (Model m) => m.Item.Save);
				new Label().BindSwipeGesture(static (Model m) => m.Item.Save, parameterGetter: static (Model m) => m.Item.Name);
				new Label().BindTapGesture(static (Model m) => m.Item.Save);
				new Label().BindTapGesture(static (Model m) => m.Item.Save, parameterGetter: static (Model m) => m.Item.Name);
				TypedBindingExtensions.Bind(new Label(), Label.TextProperty, static (Model m) => m.Item.Name, source: model);
				new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name, source: Relative.AncestorBindingContext<Model>());
			}
		}
		""";

	[Test]
	public void SixRepresentativeCalls_MatchTheSnapshotAndCompileWithoutWarnings()
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindSources.SixCalls));

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(sources.Select(static source => source.HintName), Is.EqualTo(["TypedBinds.Cases.g.cs"]));
			Snapshot.AssertMatches("TypedBinds.SixCalls.txt", sources[0].SourceText.ToString());
		}
	}

	[Test]
	public void EveryTypedBindMethod_IsInterceptedAndCalledAgain()
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", everyMethodSource));
		var expected = typeof(TypedBindingExtensions).Assembly.GetTypes()
			.SelectMany(static type => type.GetMethods())
			.Where(static method => method.Name.StartsWith("Bind", StringComparison.Ordinal)
				&& !method.IsDefined(typeof(ObsoleteAttribute), false)
				&& method.GetParameters().Any(static parameter => parameter.ParameterType.IsGenericType
					&& parameter.ParameterType.GetGenericTypeDefinition() == typeof(System.Linq.Expressions.Expression<>)))
			.Count();

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);
		var calls = GetInterceptedCalls(output, compilation);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(calls.Select(static call => call.Intercepted).Distinct(SymbolEqualityComparer.Default).Count(), Is.EqualTo(expected));
			Assert.That(calls, Has.Length.EqualTo(TypedBindHost.CountInterceptedCalls(sources)));
			Assert.That(calls.Where(static call => !SymbolEqualityComparer.Default.Equals(call.Intercepted, call.CalledAgain)), Is.Empty);
		}
	}

	[Test]
	public void DefaultLanguageVersion_CompilesTheGeneratedCodeWithoutWarnings()
	{
		// Arrange
		var parseOptions = TypedBindHost.WithInterceptors(LanguageVersion.Default, "InterceptorsNamespaces", InterceptorSupport.InterceptorsNamespace);
		var source = TypedBindHost.Usings +
			"""

			namespace Cases
			{
				public class Item { public string Name { get; set; } = ""; }

				public class Model { public Item Item { get; } = new Item(); }

				public static class Calls
				{
					public static Label Make() => new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name);
				}
			}
			""";

		// Act
		var (output, sources) = TypedBindHost.Run(source, parseOptions);

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.GetProblems(output), Is.Empty);
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(1));
		}
	}

	// BindingSource has an obsolete constructor to make this an error, which must not disappear or be reported again in the generated file
	[Test]
	public void NewSourceWithoutItsType_HasTheSameErrorsInInterceptedCalls()
	{
		// Arrange
		var compilation = TypedBindHost.CreateCompilation(null, ("Cases.cs", TypedBindHost.Usings +
			"""

			namespace Cases;

			public class Item { public string Name { get; set; } = ""; public ICommand Save { get; } = new Command(() => { }); }

			public class Model
			{
				public Item Item { get; } = new();

				public string Own { get; private set; } = "";

				public static Entry BindOwn() => new Entry().BindTwoWay(Entry.TextProperty, static (Model m) => m.Own, source: new());
			}

			public static class Calls
			{
				public static Label BindName() => new Label().Bind(Label.TextProperty, static (Model m) => m.Item.Name, source: new());

				public static Button BindSave() => new Button().BindCommand(static (Model m) => m.Item.Save, parameterGetter: static (Model m) => m.Item.Name, parameterSource: new());
			}
			"""));

		// Act
		var (output, sources) = TypedBindHost.Run(compilation);
		var messages = output.GetDiagnostics()
			.Where(static diagnostic => diagnostic.Id is "CS0619")
			.Select(static diagnostic => diagnostic.GetMessage(CultureInfo.InvariantCulture));

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(TypedBindHost.CountInterceptedCalls(sources), Is.EqualTo(3));
			Assert.That(TypedBindHost.GetProblems(output), Is.EquivalentTo(TypedBindHost.GetProblems(compilation)));
			Assert.That(messages, Has.Exactly(3).Items.And.All.EqualTo("'BindingSource<Model>.BindingSource()' is obsolete: 'Write the type of the object to bind to: source: new MyViewModel(). To read the BindingContext, leave source out.'"));
		}
	}

	// Pairs the method that each intercepted call names with the method that its interceptor calls
	static (ISymbol Intercepted, ISymbol CalledAgain)[] GetInterceptedCalls(Compilation output, Compilation input)
	{
		var pairs = new List<(ISymbol, ISymbol)>();

		foreach (var tree in input.SyntaxTrees)
		{
			var model = output.GetSemanticModel(tree);
			foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
			{
				if (model.GetInterceptorMethod(call) is not IMethodSymbol interceptor)
				{
					continue;
				}

				var body = interceptor.DeclaringSyntaxReferences.Single().GetSyntax().DescendantNodes().OfType<ArrowExpressionClauseSyntax>().Single();
				var innerCall = (InvocationExpressionSyntax)body.Expression;
				var calledAgain = (IMethodSymbol)output.GetSemanticModel(body.SyntaxTree).GetSymbolInfo(innerCall).Symbol!;
				var intercepted = (IMethodSymbol)model.GetSymbolInfo(call).Symbol!;

				pairs.Add(((intercepted.ReducedFrom ?? intercepted).OriginalDefinition, calledAgain.OriginalDefinition));
			}
		}

		return [.. pairs];
	}
}