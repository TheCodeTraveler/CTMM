using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace CommunityToolkit.Maui.Markup.SourceGenerators;

/// <summary>
/// Intercepts the typed binds that gain something from what only the compiler knows: a getter that reads through another object,
/// which is then read without being compiled at run time, and a setter that only the calling code can use, which <c>BindTwoWay</c> then writes.
/// Every other call, and every call that it can't read, keeps the run-time path with the same result.
/// A Debug build only gets the setters.
/// </summary>
[Generator(LanguageNames.CSharp)]
class TypedBindGenerator : IIncrementalGenerator
{
	internal const string CallsStepName = "Calls";
	internal const string FilesStepName = "Files";
	const string filePrefix = "TypedBinds";

	public void Initialize(IncrementalGeneratorInitializationContext context)
	{
		var calls = context.SyntaxProvider.CreateSyntaxProvider(
				static (node, _) => TypedBindSyntax.CouldBeTypedBind(node),
				static (context, token) => TypedBindReader.Read((InvocationExpressionSyntax)context.Node, context.SemanticModel, token))
			.Where(static call => call is not null)
			.Select(static (call, _) => call!)
			.WithTrackingName(CallsStepName);

		// An edit that adds, renames or deletes one of these generic methods makes .NET Hot Reload fail or ends the app,
		// so a Debug build always has the same methods, and an edit only changes the calls that they intercept
		var debugInterceptors = context.CompilationProvider.Combine(context.ParseOptionsProvider)
			.Select(static (item, _) => TypedBindReader.IsDebugBuild(item.Left) && InterceptorSupport.IsEnabled(item.Right)
				? TypedBindReader.CreateOwnSetterInterceptors(item.Left)
				: new EquatableArray<InterceptorModel>(ImmutableArray<InterceptorModel>.Empty));

		var files = calls.Collect().Combine(debugInterceptors)
			.SelectMany(static (item, _) => item.Right.IsEmpty ? GroupByFile(item.Left) : [new(GenerateMarkupExtensionsGenerator.GetHintName(filePrefix), item.Right, item.Left)])
			.WithTrackingName(FilesStepName);

		// The editor's design-time builds don't need interceptors
		context.RegisterImplementationSourceOutput(files, static (output, file) =>
			output.AddSource(file.HintName, SourceText.From(TypedBindEmitter.Emit(file), Encoding.UTF8)));
	}

	static ImmutableArray<TypedBindFileModel> GroupByFile(ImmutableArray<TypedBindCallModel> calls)
	{
		var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		return
		[
			.. calls.GroupBy(static call => call.FilePath, StringComparer.Ordinal)
				.OrderBy(static file => file.Key, StringComparer.Ordinal)
				.Select(file =>
				{
					// AddSource throws on characters that a file name may have, such as # and &
					var fileName = new string([.. Path.GetFileNameWithoutExtension(file.Key).Select(static character => char.IsLetterOrDigit(character) || character is '.' or '-' or '_' ? character : '_')]);
					var uniqueName = GenerateMarkupExtensionsGenerator.GetUniqueName($"{filePrefix}.{fileName}", names);

					return new TypedBindFileModel(GenerateMarkupExtensionsGenerator.GetHintName(uniqueName), ImmutableArray<InterceptorModel>.Empty, file.ToImmutableArray());
				})
		];
	}
}