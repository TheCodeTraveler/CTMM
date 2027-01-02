using System.ComponentModel;

namespace CommunityToolkit.Maui.Markup.DeviceTests;

// A file of its own: System.ComponentModel also has a CategoryAttribute
sealed partial class AddressViewModel : INotifyPropertyChanged
{
	public event PropertyChangedEventHandler? PropertyChanged;

	public string City
	{
		get;
		set
		{
			field = value;
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(City)));
		}
	} = string.Empty;
}
