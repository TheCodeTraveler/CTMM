namespace WrongBindingContextProbe;

sealed record MarkupException(string Message, string StackTrace);

sealed class ScenarioResult(string name)
{
	readonly Dictionary<BindableObject, string> viewNames = [];
	readonly Dictionary<string, int> viewCounts = new(StringComparer.Ordinal);

	public string Name { get; } = name;

	public bool ExpectsMarkupException { get; init; }

	public string CollectionViewHandler { get; set; } = string.Empty;

	public List<MarkupException> MarkupExceptions { get; } = [];

	public Dictionary<string, List<string>> BindingContextSequences { get; } = new(StringComparer.Ordinal);

	public List<string> ExpectedTexts { get; } = [];

	public List<string> ActualTexts { get; } = [];

	public List<string> NativeTexts { get; } = [];

	public List<string> Notes { get; } = [];

	public List<string> Failures { get; } = [];

	public bool Passed => Failures.Count is 0;

	// Must run before the typed Bind call, so that this handler also sees a BindingContext that Markup's handler throws on
	public TBindable Track<TBindable>(TBindable view, string role) where TBindable : BindableObject
	{
		var number = viewCounts.GetValueOrDefault(role) + 1;
		viewCounts[role] = number;

		var viewName = FormattableString.Invariant($"{role}#{number}");
		viewNames[view] = viewName;
		BindingContextSequences[viewName] = [];

		view.BindingContextChanged += (_, _) =>
		{
			var bindingContext = Describe(view.BindingContext);
			BindingContextSequences[viewName].Add(bindingContext);
			ProbeLog.Write($"{Name} {viewName} BindingContext {bindingContext}");
		};

		return view;
	}

	public void Note(string note)
	{
		Notes.Add(note);
		ProbeLog.Write($"{Name} NOTE {note}");
	}

	public void Fail(string failure)
	{
		Failures.Add(failure);
		ProbeLog.Write($"{Name} FAILURE {failure}");
	}

	public void AddTexts(string where, string expected, string actual, string native)
	{
		ExpectedTexts.Add($"{where}: {expected}");
		ActualTexts.Add($"{where}: {actual}");
		NativeTexts.Add($"{where}: {native}");
	}

	public void Evaluate()
	{
		if (!ExpectsMarkupException && MarkupExceptions.Count > 0)
		{
			Fail(FormattableString.Invariant($"{MarkupExceptions.Count} Markup wrong-BindingContext exception(s)"));
		}

		if (!ExpectedTexts.SequenceEqual(ActualTexts, StringComparer.Ordinal))
		{
			Fail("The MAUI texts don't match the expected texts");
		}

		if (!ExpectedTexts.SequenceEqual(NativeTexts, StringComparer.Ordinal))
		{
			Fail("The native texts don't match the expected texts");
		}
	}

	static string Describe(object? bindingContext) => bindingContext switch
	{
		null => "null",
		string text => $"String \"{text}\"",
		DataTemplate => "DataTemplate",
		Item item => $"Item({item.Name})",
		HeaderInfo info => $"HeaderInfo({info.Title})",
		_ => bindingContext.GetType().Name
	};
}
