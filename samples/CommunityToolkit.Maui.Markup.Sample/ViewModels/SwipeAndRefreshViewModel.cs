namespace CommunityToolkit.Maui.Markup.Sample.ViewModels;

sealed partial class SwipeAndRefreshViewModel : BaseViewModel
{
	public ObservableCollection<MailMessage> Messages { get; } = new(CreateMessages());

	[ObservableProperty]
	public partial bool IsRefreshing { get; set; }

	static MailMessage[] CreateMessages() =>
	[
		new("Ana Ruiz", "Design review moved to Thursday", "The room is ours until three, so please bring the latest mockups."),
		new("Build Server", "Release build passed", "All tests passed and the packages are ready to download."),
		new("Marcus Lee", "Lunch on Friday?", "A new ramen place opened around the corner."),
		new("Priya Shah", "Expense report approved", "The amount arrives with your next pay."),
		new("City Library", "Your book is due soon", "Renew it online or return it by the end of the week."),
		new("Jonas Berg", "Photos from the offsite", "I added the best ones to the shared album.")
	];

	[RelayCommand]
	static void ToggleStar(MailMessage message) => message.IsStarred = !message.IsStarred;

	[RelayCommand]
	async Task Refresh()
	{
		try
		{
			// Stands in for a network request. The list changes only after it: a change while Android draws crashes (dotnet/maui#41797)
			await Task.Delay(TimeSpan.FromSeconds(1.5));

			Messages.Clear();

			foreach (var message in CreateMessages())
			{
				Messages.Add(message);
			}
		}
		finally
		{
			IsRefreshing = false;
		}
	}

	[RelayCommand]
	void Delete(MailMessage message) => Messages.Remove(message);

	[RelayCommand]
	void Archive(MailMessage message) => Messages.Remove(message);
}
