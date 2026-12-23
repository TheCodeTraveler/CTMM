using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.Analyzers.UnitTests.WriteBackTestSources;
using Untyped = CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingContextTypeAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.UntypedBindingGetterCodeFixProvider>;
using WriteBackFix = CommunityToolkit.Maui.Markup.Analyzers.UnitTests.CSharpCodeFixVerifier<CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackAnalyzer, CommunityToolkit.Maui.Markup.Analyzers.TypedBindingWriteBackCodeFixProvider>;

namespace CommunityToolkit.Maui.Markup.Analyzers.UnitTests;

// The write-back rules read calls with a BindingSource, a relative source and the obsolete signatures that infer the getter's type from the source
[TestFixture]
public class TypedBindingWriteBackSourceTests
{
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, source: Captured);""",
		"""new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, source: Captured, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|}, source: Captured);""",
		"""new Entry().Bind(static (ReadOnlyViewModel vm) => vm.Name, source: Captured, mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, source: Relative.AncestorBindingContext<ReadOnlyViewModel>());""",
		"""new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, source: Relative.AncestorBindingContext<ReadOnlyViewModel>(), mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|}, source: new BindingSource<ReadOnlyViewModel>(Captured));""",
		"""new Entry().Bind(static (ReadOnlyViewModel vm) => vm.Name, source: new BindingSource<ReadOnlyViewModel>(Captured), mode: BindingMode.OneWay);""")]
	[TestCase(
		"""new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, source: Captured, parameterGetter: {|#0:static (ReadOnlyViewModel vm) => vm.Name|}, parameterBindingMode: BindingMode.TwoWay, parameterSource: Captured);""",
		"""new Button().BindCommand(static (ReadOnlyViewModel vm) => vm.Command, source: Captured, parameterGetter: static (ReadOnlyViewModel vm) => vm.Name, parameterBindingMode: BindingMode.OneWay, parameterSource: Captured);""")]
	[TestCase(
		"""new Label().BindTapGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: {|#0:static vm => vm.Name|}, parameterBindingMode: BindingMode.TwoWay, parameterSource: Captured);""",
		"""new Label().BindTapGesture(static (ReadOnlyViewModel vm) => vm.Command, parameterGetter: static vm => vm.Name, parameterBindingMode: BindingMode.OneWay, parameterSource: Captured);""")]
	[TestCase(
		"""new Entry().Bind(Entry.TextProperty, {|#0:static vm => vm.Name|}, source: Captured);""",
		"""new Entry().Bind(Entry.TextProperty, static vm => vm.Name, source: Captured, mode: BindingMode.OneWay);""")]
	public async Task CantWriteBack_WithASource_UsesOneWayAndKeepsIt(string call, string fixedCall)
	{
		// Act & Assert
		await WriteBackFix.VerifyCodeFixAsync(Create(call), WriteBack(), Create(fixedCall));
	}

	[TestCase(
		"""new Label().Bind(Label.TextProperty, {|#0:static (string text) => text|}, static (text, value) => { }, source: "a");""",
		"""new Label().Bind(Label.TextProperty, static (string text) => text, source: "a");""")]
	[TestCase(
		"""new Label().Bind({|#0:static (string text) => text|}, setter: static (string text, string? value) => { }, source: Relative.Self);""",
		"""new Label().Bind(static (string text) => text, source: Relative.Self);""")]
	public async Task ItemItselfWithSetter_WithASource_RemovesTheSetterAndKeepsIt(string call, string fixedCall)
	{
		// Act & Assert
		await WriteBackFix.VerifyCodeFixAsync(Create(call), ItemItself(), Create(fixedCall));
	}

	[Test]
	public async Task FixAll_WithSources_FixesEveryCall()
	{
		// Arrange
		var code = Create(
			"""
			new Entry().Bind({|#0:static (ReadOnlyViewModel vm) => vm.Name|}, source: Captured);
					new Entry().Bind(Entry.TextProperty, {|#1:static vm => vm.Name|}, source: Captured);
					new Entry().Bind(Entry.TextProperty, {|#2:static (ReadOnlyViewModel vm) => vm.Name|}, source: Relative.AncestorBindingContext<ReadOnlyViewModel>());
			""");
		var fixedCode = Create(
			"""
			new Entry().Bind(static (ReadOnlyViewModel vm) => vm.Name, source: Captured, mode: BindingMode.OneWay);
					new Entry().Bind(Entry.TextProperty, static vm => vm.Name, source: Captured, mode: BindingMode.OneWay);
					new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, source: Relative.AncestorBindingContext<ReadOnlyViewModel>(), mode: BindingMode.OneWay);
			""");
		DiagnosticResult[] expected = [WriteBack(0), WriteBack(1), WriteBack(2)];

		// Act & Assert
		await WriteBackFix.VerifyCodeFixAsync(code, expected, fixedCode);
	}

	// Each fix starts from what the other one leaves, in both orders, and both orders end in the same code
	[Test]
	public async Task ObsoleteSignatureFixAndWriteBackFix_InEitherOrder_EndInTheSameCode()
	{
		// Arrange
		const string original = "new Entry().Bind(Entry.TextProperty, static vm => vm.Name, source: Captured)";
		const string typed = "new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, source: Captured)";
		const string oneWay = "new Entry().Bind(Entry.TextProperty, static vm => vm.Name, source: Captured, mode: BindingMode.OneWay)";
		const string both = "new Entry().Bind(Entry.TextProperty, static (ReadOnlyViewModel vm) => vm.Name, source: Captured, mode: BindingMode.OneWay)";

		static string Statement(string call) => "#pragma warning disable CS1591 // The shared models have no XML docs\n" + Create(call + ";");
		static DiagnosticResult Obsolete() => new DiagnosticResult("MCTM104", DiagnosticSeverity.Warning).WithLocation(0);

		// Act & Assert
		await Untyped.VerifyCompilerWarningCodeFixAsync([Statement("{|#0:" + original + "|}")], [Obsolete()], [Statement(typed)]);
		await WriteBackFix.VerifyCodeFixAsync(Statement(typed.Replace("static (ReadOnlyViewModel vm) => vm.Name", "{|#0:static (ReadOnlyViewModel vm) => vm.Name|}", StringComparison.Ordinal)), WriteBack(), Statement(both));
		await WriteBackFix.VerifyCodeFixAsync(Statement(original.Replace("static vm => vm.Name", "{|#0:static vm => vm.Name|}", StringComparison.Ordinal)), WriteBack(), Statement(oneWay));
		await Untyped.VerifyCompilerWarningCodeFixAsync([Statement("{|#0:" + oneWay + "|}")], [Obsolete()], [Statement(both)]);
	}

	static DiagnosticResult ItemItself() => new DiagnosticResult("MCTM008", DiagnosticSeverity.Error).WithLocation(0);

	static DiagnosticResult WriteBack() => WriteBack(0);

	static DiagnosticResult WriteBack(int location) => new DiagnosticResult("MCTM010", DiagnosticSeverity.Warning).WithLocation(location);
}