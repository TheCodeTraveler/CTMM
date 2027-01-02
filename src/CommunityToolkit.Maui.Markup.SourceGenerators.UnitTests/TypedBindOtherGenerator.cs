using Microsoft.CodeAnalysis;

namespace CommunityToolkit.Maui.Markup.SourceGenerators.UnitTests;

/// <summary>
/// Adds what Markup's generator can't see, as other generators do in an app: the field for an x:Name, the property and the <c>BindableProperty</c>
/// of a <c>[BindableProperty]</c>, and a method that returns the control.
/// </summary>
sealed class TypedBindOtherGenerator : IIncrementalGenerator
{
	const string members =
		"""
		using Microsoft.Maui.Controls;

		namespace Cases;

		public partial class Page
		{
			RatingEntry SearchEntry = new();
		}

		public partial class RatingEntry
		{
			public static readonly BindableProperty StarsProperty = BindableProperty.Create(nameof(Stars), typeof(int), typeof(RatingEntry), 0);

			public int Stars
			{
				get => (int)GetValue(StarsProperty);
				set => SetValue(StarsProperty, value);
			}
		}

		public static class RatingEntryExtensions
		{
			public static TRatingEntry Stars<TRatingEntry>(this TRatingEntry entry, int stars) where TRatingEntry : RatingEntry
			{
				entry.Stars = stars;
				return entry;
			}
		}
		""";

	public void Initialize(IncrementalGeneratorInitializationContext context) =>
		context.RegisterSourceOutput(context.CompilationProvider, static (output, _) => output.AddSource("OtherMembers.g.cs", members.ReplaceLineEndings("\n")));

	// A page with a private setter, around one of the members that this generator adds
	public static string CreatePage(string body, string appCode = "") => TypedBindHost.Usings +
		$$"""

		namespace Cases;

		public partial class Page : ContentPage
		{
			public string Search { get; private set; } = "";

			public string Title2 { get; set; } = "";

			public Place Place { get; } = new();

			public int Rating { get; private set; }

			public string Run()
			{
				{{body}}
			}
		}

		public class Place { public string Name { get; set; } = ""; }

		public partial class RatingEntry : Entry;

		{{appCode}}

		public static class All
		{
			public static string Edit() => new Page().Run();
		}
		""";
}
