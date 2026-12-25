using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// The app as Markup's source generator sees it, which decides whether BindTwoWay writes a setter that only the calling class can use.
/// The build's compilation has the generator's interceptors and the editor's doesn't, so looking for them would make the two disagree.
/// </summary>
sealed class TypedBindGeneratorInput(Compilation compilation)
{
	// A generator doesn't see what any generator adds, so a member from such a file leaves the call unresolved for Markup's.
	static readonly string[] generatedFileSuffixes = [".g.cs", ".g.i.cs", ".sg.cs", ".xsg.cs", ".generated.cs"];

	readonly Lazy<Compilation> generatorCompilation = new(() => compilation.RemoveSyntaxTrees(compilation.SyntaxTrees.Where(static tree => IsGeneratorOutput(tree))));

	/// <param name="invocation">A BindTwoWay call, or a Bind call that could become one.</param>
	/// <param name="getterName">The parameter that takes the lambda.</param>
	/// <param name="cancellationToken">Cancels the question.</param>
	public bool WritesOwnSetter(InvocationExpressionSyntax invocation, string getterName, CancellationToken cancellationToken)
	{
		var tree = invocation.SyntaxTree;

		return InterceptorSupport.IsEnabled(tree.Options)
			&& TypedBindSyntax.CouldBeTypedBind(invocation, isTwoWay: true)
			&& generatorCompilation.Value.ContainsSyntaxTree(tree)
			&& TypedBindReader.WritesOwnSetter(invocation, getterName, generatorCompilation.Value.GetSemanticModel(tree), cancellationToken);
	}

	// The SDK's global usings file ends in .g.cs too, but generators see it, and it declares no type.
	static bool IsGeneratorOutput(SyntaxTree tree)
		=> generatedFileSuffixes.Any(suffix => tree.FilePath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
			&& tree.GetRoot().DescendantNodes(static node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax).Any(static node => node is BaseTypeDeclarationSyntax);
}