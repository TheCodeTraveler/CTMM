using CommunityToolkit.Maui.Markup.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace CommunityToolkit.Maui.Markup.Analyzers;

/// <summary>
/// The compilation as Markup's source generator sees it, which says whether it writes back for a call. It doesn't ask for the call's interceptor, which an editor's compilation may not have.
/// </summary>
sealed class TypedBindGeneratorInput(Compilation compilation)
{
	// A generator doesn't see what any generator adds, so a member from such a file leaves the call unresolved for Markup's.
	static readonly string[] generatedFileSuffixes = [".g.cs", ".g.i.cs", ".sg.cs", ".xsg.cs", ".generated.cs"];

	readonly Lazy<Compilation> generatorCompilation = new(() => compilation.RemoveSyntaxTrees(compilation.SyntaxTrees.Where(static tree => IsGeneratorOutput(tree))));

	public bool WritesBack(InvocationExpressionSyntax invocation, string getterName, CancellationToken cancellationToken)
	{
		if (!InterceptorSupport.IsEnabled(invocation.SyntaxTree.Options) || !TypedBindSyntax.CouldBeTypedBind(invocation))
		{
			return false;
		}

		var semanticModel = generatorCompilation.Value.GetSemanticModel(invocation.SyntaxTree);

		return TypedBindReader.Read(invocation, semanticModel, cancellationToken) is TypedBindCallModel call
			&& call.Interceptor.Parameters.Any(parameter => parameter.Name == getterName && parameter.Getter is { IsSetterAccessible: true });
	}

	// The SDK's global usings file ends in .g.cs too, is a real input of generators, and declares no type
	static bool IsGeneratorOutput(SyntaxTree tree)
		=> generatedFileSuffixes.Any(suffix => tree.FilePath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
			&& tree.GetRoot().DescendantNodes(static node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax).Any(static node => node is BaseTypeDeclarationSyntax);
}