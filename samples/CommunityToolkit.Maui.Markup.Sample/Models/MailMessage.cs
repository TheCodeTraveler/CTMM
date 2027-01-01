namespace CommunityToolkit.Maui.Markup.Sample.Models;

sealed partial class MailMessage(string sender, string subject, string preview) : ObservableObject
{
	public string Sender { get; } = sender;

	public string Subject { get; } = subject;

	public string Preview { get; } = preview;

	[ObservableProperty]
	public partial bool IsStarred { get; set; }
}
