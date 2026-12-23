using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

static class InterceptorSupport
{
	public const string InterceptorsNamespace = "CommunityToolkit.Maui.Markup.Generated";

	// Below C# 11, which adds the file-local types in the generated code, or without the namespace, an interceptor is a compile error.
	// The compiler neither trims the entries nor reads another feature, so this doesn't either.
	public static bool IsEnabled(ParseOptions options) => options is CSharpParseOptions { LanguageVersion: >= LanguageVersion.CSharp11 }
		&& options.Features.Where(static feature => feature.Key is "InterceptorsNamespaces")
			.SelectMany(static feature => feature.Value.Split(';'))
			.Any(static entry => IsOrContainsInterceptorsNamespace(entry));

	static bool IsOrContainsInterceptorsNamespace(string namespaceName) => namespaceName is InterceptorsNamespace
		|| (namespaceName.Length > 0 && InterceptorsNamespace.StartsWith(namespaceName + ".", StringComparison.Ordinal));
}