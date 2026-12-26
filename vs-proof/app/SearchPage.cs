using CommunityToolkit.Maui.Markup;

namespace VsProof;

public sealed partial class SearchPage : ContentPage, IRebuildOnHotReload
{
	readonly string topic;
	readonly Label searchLabel;

	public SearchPage(string topic)
	{
		this.topic = topic;

		Content = new Label().Text($"version 1 {this.topic}").Assign(out searchLabel);
	}

	public string Describe() => $"[{searchLabel.Text}] readonlyFieldIsContent={ReferenceEquals(Content, searchLabel)}";
}
