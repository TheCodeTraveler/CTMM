using System.ComponentModel;

namespace WrongBindingContextProbe;

sealed record Item(string Name);

sealed record HeaderInfo(string Title);

// partial, because CsWinRT1028 is an error for a class that implements an interface WinRT knows
sealed partial class PageViewModel : INotifyPropertyChanged
{
	HeaderInfo? header;

	public PageViewModel(int itemCount = 0) => Items = [.. Enumerable.Range(0, itemCount).Select(static index => new Item(FormattableString.Invariant($"Item {index}")))];

	public event PropertyChangedEventHandler? PropertyChanged;

	public List<Item> Items { get; }

	public HeaderInfo? Header
	{
		get => header;
		set
		{
			header = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Header)));
		}
	}
}
