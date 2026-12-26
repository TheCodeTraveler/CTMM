using CommunityToolkit.Maui.Markup;
using CommunityToolkit.Maui.Markup.SourceGenerators;

// Each row is one MAUI property that the build turns into a public Markup method.
// The VisualElement, View and ItemsView rows keep the names released in 9.0.0.

[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.HeightRequest), MethodName = "Height", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.WidthRequest), MethodName = "Width", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.MinimumHeightRequest), MethodName = "MinHeight", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.MinimumWidthRequest), MethodName = "MinWidth", ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.AnchorX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.AnchorY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Background), ReceiverName = "element", ParameterName = "backgroundBrush")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.BackgroundColor), ReceiverName = "element", ParameterName = "color")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Clip), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.FlowDirection), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.InputTransparent), ReceiverName = "element",
	// MAUI's summary says that true turns hit testing on
	Description = "Gets or sets whether touch and pointer input passes through this element to what is behind it.")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.IsEnabled), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.IsVisible), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Opacity), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Rotation), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.RotationX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.RotationY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.ScaleX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.ScaleY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.TranslationX), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.TranslationY), ReceiverName = "element")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.ZIndex), ReceiverName = "element")]

[assembly: MarkupSetter(typeof(View), nameof(View.Margin))]

[assembly: MarkupTextAlignment]

// EntryCell's methods shipped in 9.0.0, so they stay until the .NET 12 release
#pragma warning disable CS0618
[assembly: MarkupObsoletion(typeof(EntryCell), MarkupDiagnosticIds.EntryCellTextAlignment)]
#pragma warning restore CS0618

[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.EmptyView), ParameterName = "view")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.EmptyViewTemplate), ParameterName = "view")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.HorizontalScrollBarVisibility), ParameterName = "visibility")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.ItemsSource))]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.ItemsUpdatingScrollMode), ParameterName = "mode")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.ItemTemplate), ParameterName = "template")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.RemainingItemsThreshold), ParameterName = "threshold")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.RemainingItemsThresholdReachedCommand), ParameterName = "command")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.RemainingItemsThresholdReachedCommandParameter), ParameterName = "parameter")]
[assembly: MarkupSetter(typeof(ItemsView), nameof(ItemsView.VerticalScrollBarVisibility), ParameterName = "visibility")]

// The generated parameter docs can't say that null removes the content, or how to call the method inside a subclass
[assembly: MarkupSetter(typeof(ContentView), nameof(ContentView.Content),
	Description = "Gets or sets the single view shown inside the content view, or <see langword=\"null\"/> to remove it. Also covers controls that derive from <see cref=\"global::Microsoft.Maui.Controls.ContentView\"/>, such as <see cref=\"global::Microsoft.Maui.Controls.RefreshView\"/>, <see cref=\"global::Microsoft.Maui.Controls.SwipeView\"/> and <see cref=\"global::Microsoft.Maui.Controls.SwipeItemView\"/>. In a subclass, call <c>this.Content(...)</c>.")]
[assembly: MarkupSetter(typeof(ContentPage), nameof(ContentPage.Content),
	Description = "Gets or sets the single view shown inside the page, or <see langword=\"null\"/> to remove it. In a subclass, call <c>this.Content(...)</c>.")]
[assembly: MarkupSetter(typeof(Border), nameof(Border.Content),
	Description = "Gets or sets the single view shown inside the border, or <see langword=\"null\"/> to remove it.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.Content),
	Description = "Gets or sets the single view that the scroll view scrolls, or <see langword=\"null\"/> to remove it.")]
[assembly: MarkupSetter(typeof(ContentPresenter), nameof(ContentPresenter.Content),
	Description = "Gets or sets the single view shown inside the content presenter, or <see langword=\"null\"/> to remove it.")]

// The types of the rows below are generated whole by the lines at the end of the file.
// A row here only replaces a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(Layout), nameof(Layout.CascadeInputTransparent),
	// MAUI's summary misspells "transparency" and doesn't say what false does
	Description = "Gets or sets whether the children of this layout are also input transparent when the layout's <see cref=\"global::Microsoft.Maui.Controls.VisualElement.InputTransparent\"/> is <see langword=\"true\"/>. With <see langword=\"false\"/>, the children still receive input. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.CascadeInputTransparent),
	// The typeof(ScrollView) line skips it, because ScrollView hides its base class's property with new.
	// MAUI's summary doesn't say that the content can't be interactive while the scroll view is input transparent
	Description = "Gets or sets whether the content is also input transparent when the scroll view is. In .NET MAUI 11, an input-transparent scroll view also blocks input to its content, even with <see langword=\"false\"/>. To let input through a container and keep its children interactive, use a <see cref=\"global::Microsoft.Maui.Controls.Layout\"/> instead. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(StackBase), nameof(StackBase.Spacing),
	// MAUI has no summary for it
	Description = "Gets or sets the amount of space between child elements. The default value is 0.")]
[assembly: MarkupSetter(typeof(StackLayout), nameof(StackLayout.Orientation),
	// MAUI's summary drops the "in" of "the direction in which"
	Description = "Gets or sets the direction in which child elements are positioned. The default value is <see cref=\"global::Microsoft.Maui.Controls.StackOrientation.Vertical\"/>.")]
[assembly: MarkupSetter(typeof(FlexLayout), nameof(FlexLayout.JustifyContent),
	// MAUI's summary repeats "that"
	Description = "Gets or sets how child elements are justified along the main axis when there is extra space.")]
[assembly: MarkupSetter(typeof(FlexLayout), nameof(FlexLayout.Direction),
	// MAUI's summary only repeats the name
	Description = "Gets or sets whether child elements are placed in rows or columns, and whether their order is reversed. The default value is <see cref=\"global::Microsoft.Maui.Layouts.FlexDirection.Row\"/>.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.Orientation),
	// MAUI's summary only repeats the name
	Description = "Gets or sets the directions in which the content scrolls (vertically, horizontally, both or neither). The default value is <see cref=\"global::Microsoft.Maui.ScrollOrientation.Vertical\"/>.")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.HorizontalScrollBarVisibility),
	// MAUI's summary only repeats the name
	Description = "Gets or sets when the horizontal scroll bar is visible (always, never, or as the platform decides, which is the default).")]
[assembly: MarkupSetter(typeof(ScrollView), nameof(ScrollView.VerticalScrollBarVisibility),
	// MAUI's summary only repeats the name
	Description = "Gets or sets when the vertical scroll bar is visible (always, never, or as the platform decides, which is the default).")]

[assembly: MarkupSetter(typeof(Picker), nameof(Picker.Title),
	// MAUI's summary doesn't say what the title is for or where it shows
	Description = "Gets or sets the text that tells the user what to choose. Depending on the platform, it shows as a placeholder, a dialog title or a header.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.ItemsSource),
	// MAUI's summary speaks of a template, which a picker doesn't have
	Description = "Gets or sets the list of items to choose from. It takes an <see cref=\"global::System.Collections.IList\"/>, such as a list or an array, so call <c>ToList()</c> on any other sequence. A picker has no item template: <see cref=\"global::Microsoft.Maui.Controls.Picker.ItemDisplayBinding\"/> chooses the text of each item. While a list is set, <see cref=\"global::Microsoft.Maui.Controls.Picker.Items\"/> can't be changed.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.SelectedItem),
	// MAUI's summary doesn't say what null means, or that an item set before the list is loaded can be lost
	Description = "Gets or sets the selected item, or <see langword=\"null\"/> when nothing is selected. Set or bind it after the texts that <c>Items</c> adds. In .NET MAUI 11, an empty <see cref=\"global::Microsoft.Maui.Controls.Picker.ItemsSource\"/> can clear the selected item, and a two-way binding then writes <see langword=\"null\"/> to the view model: for a list that loads later, set the item after the list has loaded.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.FontAttributes),
	// MAUI's summary says "gets" only and speaks of searchbar text
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.FontAutoScalingEnabled),
	// MAUI's summary only repeats the name
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off.")]
[assembly: MarkupSetter(typeof(Picker), nameof(Picker.IsOpen),
	// MAUI's summary doesn't say that setting it opens the list, or where it doesn't close it
	Description = "Gets or sets whether the list of items is open. Set it to <see langword=\"true\"/> to open the list. A list set to open before the page is shown opens when the page appears. In .NET MAUI 11, <see langword=\"false\"/> doesn't close the list on Mac Catalyst.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.FontAttributes),
	// MAUI's summary says "gets" only and doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.CharacterSpacing),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the character spacing for the date picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.FontAutoScalingEnabled),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.FontFamily),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the font family for the date picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.Format),
	// MAUI's summary doesn't say what kind of format it is, or where it's ignored
	Description = "Gets or sets how the date is shown, as a .NET date format string such as <c>yyyy-MM-dd</c>. The default value is <c>d</c>, the short date. To get the default, pass <c>\"d\"</c>, not <see langword=\"null\"/>: with <see langword=\"null\"/>, Android also shows the time. In .NET MAUI 11, Mac Catalyst ignores it, and Windows understands only simple patterns of day, month and year.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.Date),
	// MAUI's summary doesn't say what happens outside the range or to the time of day, or which dates a platform shows or stores differently
	Description = "Gets or sets the selected date, or <see langword=\"null\"/> for no date. A date outside <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MinimumDate\"/> to <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MaximumDate\"/> is moved to the nearest one, and the time of day is dropped. In .NET MAUI 11, Mac Catalyst shows today for <see langword=\"null\"/>, and when the page opens, Windows changes a date whose year is more than 100 years ago, even with an earlier <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MinimumDate\"/>.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.MinimumDate),
	// MAUI's summary doesn't say that a date after MaximumDate is ignored, or that it can move Date
	Description = "Gets or sets the earliest date that the user can select, or <see langword=\"null\"/> for no limit (Windows then allows 100 years before today). The default value is January 1, 1900. .NET MAUI ignores a date after <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MaximumDate\"/>. It moves an earlier <see cref=\"global::Microsoft.Maui.Controls.DatePicker.Date\"/> to the minimum, which stops a one-way binding, so set the minimum before binding the date. Use <see cref=\"global::CommunityToolkit.Maui.Markup.DatePickerExtensions.Range{TDatePicker}(TDatePicker, global::System.DateTime?, global::System.DateTime?)\"/> to set both.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.MaximumDate),
	// MAUI's summary doesn't say that a date before MinimumDate is ignored, or that it can move Date
	Description = "Gets or sets the latest date that the user can select, or <see langword=\"null\"/> for no limit (Windows then allows 100 years after today). The default value is December 31, 2100. .NET MAUI ignores a date before <see cref=\"global::Microsoft.Maui.Controls.DatePicker.MinimumDate\"/>. It moves a later <see cref=\"global::Microsoft.Maui.Controls.DatePicker.Date\"/> to the maximum, which stops a one-way binding, so set the maximum before binding the date. Use <see cref=\"global::CommunityToolkit.Maui.Markup.DatePickerExtensions.Range{TDatePicker}(TDatePicker, global::System.DateTime?, global::System.DateTime?)\"/> to set both.")]
[assembly: MarkupSetter(typeof(DatePicker), nameof(DatePicker.IsOpen),
	// MAUI's summary doesn't say that setting it opens the calendar, or where it doesn't work
	Description = "Gets or sets whether the calendar is open. Set it to <see langword=\"true\"/> to open the calendar. A calendar set to open before the page is shown opens when the page appears. In .NET MAUI 11, setting it opens and closes nothing on Mac Catalyst.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.FontAttributes),
	// MAUI's summary leaves out that a text can be both, and that Mac Catalyst ignores it
	Description = "Gets or sets whether the text is bold, italic, both (<c>FontAttributes.Bold | FontAttributes.Italic</c>) or neither, which is the default. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.CharacterSpacing),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the character spacing for the time picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.FontFamily),
	// MAUI's summary doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets the font family for the time picker text. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.FontAutoScalingEnabled),
	// MAUI's summary only repeats the name and doesn't say that Mac Catalyst ignores it
	Description = "Gets or sets whether the font size follows the text size that the user chose in the device settings. The default value is <see langword=\"true\"/>, so pass <see langword=\"false\"/> to turn scaling off. In .NET MAUI 11, Mac Catalyst ignores it.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.Format),
	// MAUI's summary doesn't say what kind of format it is, or where it's ignored
	Description = "Gets or sets how the time is shown, as a .NET date and time format string such as <c>HH:mm</c> (not a <see cref=\"global::System.TimeSpan\"/> format). The default value is <c>t</c>, the short time. In .NET MAUI 11, Mac Catalyst ignores it, and Windows only takes from it whether the clock has 24 hours (an H) or 12.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.Time),
	// MAUI's summary doesn't say which times are ignored, or what Mac Catalyst shows for null
	Description = "Gets or sets the selected time of day, or <see langword=\"null\"/> for no time. .NET MAUI ignores a negative time and one of 24 hours or more. In .NET MAUI 11, Mac Catalyst shows midnight for <see langword=\"null\"/>.")]
[assembly: MarkupSetter(typeof(TimePicker), nameof(TimePicker.IsOpen),
	// MAUI's summary doesn't say that setting it opens the clock, or where it doesn't work
	Description = "Gets or sets whether the clock is open. Set it to <see langword=\"true\"/> to open the clock. A clock set to open before the page is shown opens when the page appears. In .NET MAUI 11, setting it opens nothing on Mac Catalyst, and on Windows it stays <see langword=\"true\"/> after the user closes the clock: set it to <see langword=\"false\"/> and then to <see langword=\"true\"/> to open the clock again.")]

// .NET MAUI ignores Position when it's set before the layout has a parent
[assembly: MarkupSkip(typeof(FlexLayout), nameof(FlexLayout.Position))]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Layout), "IgnoreSafeArea")]
[assembly: MarkupSkip(typeof(ScrollView), "LayoutAreaOverride")]

[assembly: GenerateMarkupExtensions(typeof(Layout))]
[assembly: GenerateMarkupExtensions(typeof(StackBase))]
[assembly: GenerateMarkupExtensions(typeof(StackLayout))]
[assembly: GenerateMarkupExtensions(typeof(FlexLayout))]
[assembly: GenerateMarkupExtensions(typeof(Grid))]
[assembly: GenerateMarkupExtensions(typeof(ScrollView))]
// The types below are generated whole too. These rows only replace a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(BindableObject), nameof(BindableObject.BindingContext),
	// MAUI's summary says that the object's properties are the targets of the bindings
	Description = "Gets or sets the object that this element's bindings read from. Child elements inherit it. To keep an element from inheriting its parent's, set <see langword=\"null\"/> before adding the element to the parent.")]
[assembly: MarkupSetter(typeof(Element), nameof(Element.StyleId),
	// MAUI's summary doesn't say what reads it
	Description = "Gets or sets a value that identifies this element, which a CSS <c>#id</c> selector matches.")]
[assembly: MarkupSetter(typeof(VisualElement), nameof(VisualElement.Resources),
	// MAUI's summary doesn't say who sees the dictionary or what null does
	Description = "Gets or sets the resource dictionary in which this element and its children look keys up. It replaces the current dictionary, and <see langword=\"null\"/> removes it.")]
[assembly: MarkupSetter(typeof(View), nameof(View.VerticalOptions),
	// MAUI's summary says "arrange" for "arranged"
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.LayoutOptions\"/> that define how the element gets arranged vertically in a layout cycle.")]

// .NET MAUI sets these itself
[assembly: MarkupSkip(typeof(Element), nameof(Element.Parent))]
[assembly: MarkupSkip(typeof(Element), nameof(Element.Handler))]

// The layout's output, not its input
[assembly: MarkupSkip(typeof(VisualElement), nameof(VisualElement.Frame))]

// .NET MAUI's handlers ignore it, so the method would do nothing
[assembly: MarkupSkip(typeof(VisualElement), nameof(VisualElement.Visual))]

[assembly: MarkupAttached(typeof(HandlerProperties), nameof(HandlerProperties.DisconnectPolicyProperty), typeof(VisualElement),
	Description = "Gets or sets whether the handlers of this element and of the elements inside it disconnect automatically. With <c>Manual</c>, call <c>DisconnectHandler()</c> on each of these handlers yourself.")]

[assembly: GenerateMarkupExtensions(typeof(BindableObject))]
[assembly: GenerateMarkupExtensions(typeof(Element))]
[assembly: GenerateMarkupExtensions(typeof(VisualElement))]
[assembly: GenerateMarkupExtensions(typeof(View))]

// Shell, its items, BackButtonBehavior and SearchHandler are generated whole too. These rows only replace a MAUI summary that is missing, wrong or unclear.
[assembly: GenerateMarkupExtensions(typeof(Shell))]
[assembly: GenerateMarkupExtensions(typeof(BaseShellItem))]
[assembly: GenerateMarkupExtensions(typeof(ShellGroupItem))]
[assembly: GenerateMarkupExtensions(typeof(ShellItem))]
[assembly: GenerateMarkupExtensions(typeof(ShellSection))]
[assembly: GenerateMarkupExtensions(typeof(ShellContent))]
[assembly: GenerateMarkupExtensions(typeof(ShellContentQueryParameter))]
[assembly: GenerateMarkupExtensions(typeof(BackButtonBehavior))]
[assembly: GenerateMarkupExtensions(typeof(SearchHandler))]

// Obsolete in .NET MAUI
[assembly: MarkupSkip(typeof(SearchHandler), "DisplayMemberName")]

// Hand-written in RoutingExtensions, for every Element as in .NET MAUI's Routing, and so that null throws at the call
[assembly: MarkupSkip(typeof(BaseShellItem), nameof(BaseShellItem.Route))]

[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBehavior),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout opens over the page, always shows beside it or is disabled. Without a value, it works in a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> and is disabled in a <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutIsPresented),
	// MAUI's summary says "visible status"
	Description = "Gets or sets whether the flyout is open. .NET MAUI updates it when the user opens or closes the flyout.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutWidth),
	// MAUI's summary doesn't explain the default value
	Description = "Gets or sets the width of the flyout. The default value, -1, keeps the platform's width.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeight),
	// MAUI's summary doesn't explain the default value
	Description = "Gets or sets the height of the flyout. The default value, -1, is the full height.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackdrop),
	// MAUI's summary doesn't say what the backdrop is
	Description = "Gets or sets the brush that covers the page while the flyout is open. <see langword=\"null\"/> keeps the default.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackground),
	// MAUI's summary says that it is a color, and not which of the two backgrounds wins
	Description = "Gets or sets the brush that paints the flyout's background. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutBackgroundColor\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackgroundColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the background color of the flyout. <see langword=\"null\"/> keeps the platform's color.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackgroundImage),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the image behind the content of the flyout, or <see langword=\"null\"/> to remove it.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutBackgroundImageAspect),
	// MAUI's summary calls it an aspect ratio
	Description = "Gets or sets how the flyout's background image fills the flyout. The default value is <see cref=\"global::Microsoft.Maui.Aspect.AspectFit\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeaderBehavior),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout's header stays in place, scrolls away or shrinks when the user scrolls the flyout.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutVerticalScrollMode),
	// MAUI's summary doesn't start with "Gets or sets" and doesn't name the default
	Description = "Gets or sets whether the list of items in the flyout scrolls. The default value is <see cref=\"global::Microsoft.Maui.Controls.ScrollMode.Auto\"/>, which scrolls when the items don't fit.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutIcon),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the icon of the button that opens the flyout. <see langword=\"null\"/> keeps the default icon.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeader),
	// MAUI's type is object, but it shows only a View
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.View\"/> at the top of the flyout, or <see langword=\"null\"/> to remove it. A value that isn't a <see cref=\"global::Microsoft.Maui.Controls.View\"/> shows nothing. <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutHeaderTemplate\"/> wins when it is set.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutFooter),
	// MAUI's type is object, but it shows only a View
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.View\"/> at the bottom of the flyout, or <see langword=\"null\"/> to remove it. A value that isn't a <see cref=\"global::Microsoft.Maui.Controls.View\"/> shows nothing. <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutFooterTemplate\"/> wins when it is set.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutContent),
	// MAUI has no summary for it
	Description = "Gets or sets the <see cref=\"global::Microsoft.Maui.Controls.View\"/> that replaces the list of items in the flyout. <see langword=\"null\"/> brings the list back. A value that isn't a <see cref=\"global::Microsoft.Maui.Controls.View\"/> is ignored. <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutContentTemplate\"/> wins when it is set.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutHeaderTemplate), ParameterName = "template",
	// MAUI's summary doesn't say which of the two wins
	Description = "Gets or sets the template that creates the flyout's header. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutHeader\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutFooterTemplate), ParameterName = "template",
	// MAUI's summary doesn't say which of the two wins
	Description = "Gets or sets the template that creates the flyout's footer. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutFooter\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.FlyoutContentTemplate), ParameterName = "template",
	// MAUI has no summary for it
	Description = "Gets or sets the template that creates the view that replaces the list of items in the flyout. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.FlyoutContent\"/>.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.ItemTemplate), ParameterName = "template",
	// MAUI's summary says "the Items", but the template makes the rows of the flyout
	Description = "Gets or sets the template of the rows that the flyout shows for flyout items, tabs and contents. Each row's binding context is a <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem\"/>. An item's own template wins. <see langword=\"null\"/> keeps the default look.")]
[assembly: MarkupSetter(typeof(Shell), nameof(Shell.MenuItemTemplate), ParameterName = "template",
	// MAUI's summary doesn't say where the menu items show, or that MAUI wraps a menu item of the Shell in an internal ShellItem
	Description = "Gets or sets the template of the rows that the flyout shows for menu items. For a menu item in <see cref=\"global::Microsoft.Maui.Controls.Shell.Items\"/>, the row's binding context is a <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem\"/>: bind to its <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.Title\"/>, not to <see cref=\"global::Microsoft.Maui.Controls.MenuItem.Text\"/>. A menu item's own template wins. <see langword=\"null\"/> keeps the default look.")]

// .NET MAUI's own methods take every BindableObject. ShellSetting in the Analyzers project lists the objects that it reads each value from: MCTM019 and MCTM020 report the others.
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.BackButtonBehaviorProperty), typeof(BindableObject),
	// A page without a value uses the Shell's, and .NET MAUI reads no other type (Shell.GetEffectiveBackButtonBehavior)
	Description = "Gets or sets how the back button looks and what it does while a page is current. Set it on the page, or on the Shell for every page that has none. .NET MAUI ignores it on other objects.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.PresentationModeProperty), typeof(BindableObject),
	// MAUI's parameter text talks about the visibility of the tabs
	Description = "Gets or sets whether Shell pushes a page or shows it as a modal page, and whether that is animated. Set it on the page before Shell navigates to it: .NET MAUI ignores it on the Shell and its items. The default value is <see cref=\"global::Microsoft.Maui.Controls.PresentationMode.Animated\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutBehaviorProperty), typeof(BindableObject),
	// MAUI's summary doesn't say what the values choose between, or whose value wins
	Description = "Gets or sets whether the flyout opens over the page, always shows beside it or is disabled. The page's value wins, then its tab's, its flyout item's and the Shell's. Without any, the flyout works in a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> and is disabled in a <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.NavBarIsVisibleProperty), typeof(BindableObject),
	// iOS reads only the page's value, which .NET MAUI copies from the Shell until the Shell is shown
	Description = "Gets or sets whether the navigation bar shows while this page is current. Set it on the page, or on the Shell before it is shown. Without a value, Android and Windows hide a bar that has nothing to show.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.NavBarVisibilityAnimationEnabledProperty), typeof(BindableObject),
	// Only .NET MAUI's iOS code reads it
	Description = "Gets or sets whether the navigation bar slides in and out when it shows or hides, on iOS and Mac Catalyst. Android and Windows ignore it. Set it on the page, or on the Shell before it is shown. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.NavBarHasShadowProperty), typeof(BindableObject),
	// Windows has no code that reads it, and Android's code gives a Material 3 bar no shadow
	Description = "Gets or sets whether the navigation bar has a shadow while this page is current. Set it on the page, or on the Shell before it is shown. Android has the shadow by default, and none with Material 3. Windows ignores it.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.SearchHandlerProperty), typeof(BindableObject),
	// iOS and Android read only the current page's value. Windows also asks the items around it, but not the Shell
	Description = "Gets or sets the search box in the navigation bar while a page is current. Set it on the page. .NET MAUI ignores it on the Shell, and on a Shell item it works only on Windows. <see langword=\"null\"/> removes the search box.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutItemIsVisibleProperty), typeof(BindableObject),
	Description = "Gets or sets whether the flyout lists this item, such as a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or a <see cref=\"global::Microsoft.Maui.Controls.MenuItem\"/>. .NET MAUI ignores it on a page and on the Shell. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarIsVisibleProperty), typeof(BindableObject),
	// .NET MAUI copies the value of a Shell or an item to its contents, and a content's value wins over its page's
	Description = "Gets or sets whether the tab bar shows while this page or item is current. Without a value, it shows when there is more than one tab. A value set on a Shell, <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> or <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> before the Shell is shown wins over the pages' values.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TitleViewProperty), typeof(BindableObject),
	Description = "Gets or sets the view that replaces the title in the navigation bar while this page or item is current. <see langword=\"null\"/> on a page brings the title back, also when the Shell has a title view.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.MenuItemTemplateProperty), typeof(BindableObject), ParameterName = "template",
	// A ShellContent's template is read before the menu item's own (Shell.GetBindableObjectWithFlyoutItemTemplate)
	Description = "Gets or sets the template of a menu item's row in the flyout. Set it on the <see cref=\"global::Microsoft.Maui.Controls.MenuItem\"/>, or on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> for all of its menu items, where it wins over their own. It wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.MenuItemTemplate\"/>. For a menu item in <see cref=\"global::Microsoft.Maui.Controls.Shell.Items\"/>, the row's binding context is a <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem\"/>: bind to its <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.Title\"/>, not to <see cref=\"global::Microsoft.Maui.Controls.MenuItem.Text\"/>. With <see langword=\"null\"/>, the row has the default look.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.ItemTemplateProperty), typeof(BindableObject), ParameterName = "template",
	// MAUI's summary doesn't say that the template makes a row of the flyout
	Description = "Gets or sets the template of an item's row in the flyout. .NET MAUI ignores it on a page and on a <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/>, which has no row. It wins over <see cref=\"global::Microsoft.Maui.Controls.Shell.ItemTemplate\"/>. With <see langword=\"null\"/>, the row has the default look.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.BackgroundColorProperty), typeof(BindableObject),
	// Shell hides VisualElement.BackgroundColorProperty with its own, so the two methods set different things on a Shell
	Description = "Gets or sets the background color of the navigation bar. On a tab, a flyout item or the Shell, it also colors a tab bar that has no color of its own, except on iOS 26 and Mac Catalyst. On a Shell, <c>BackgroundColor(...)</c> sets the page background instead, not the bar. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.BackgroundProperty), typeof(BindableObject),
	// Shell hides VisualElement.BackgroundProperty with its own, so the two methods set different things on a Shell
	Description = "Gets or sets the brush that paints the background of the navigation bar. It wins over <c>ShellBackgroundColor(...)</c>. On a tab, a flyout item or the Shell, it also paints a tab bar that has no color of its own, except on Windows. On a Shell, <c>Background(...)</c> sets the page background instead, not the bar. <see langword=\"null\"/> uses the brush of the tab, the flyout item or the Shell that it is in.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.ForegroundColorProperty), typeof(BindableObject),
	// MAUI's text doesn't name the selected tab
	Description = "Gets or sets the color of the back button and the icons in the navigation bar. On a tab, a flyout item or the Shell, it also colors the selected tab when the tab bar has no color of its own. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color. On Windows, the back button is in the window's title bar, which doesn't get the navigation bar's color, so a light color can be unreadable there.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TitleColorProperty), typeof(BindableObject),
	// MAUI's summary says that it is the tab bar's title
	Description = "Gets or sets the color of the title in the navigation bar. On a tab, a flyout item or the Shell, it also colors the selected tab's title when the tab bar has no color of its own. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.DisabledColorProperty), typeof(BindableObject),
	// MAUI uses it only as the fallback for TabBarDisabledColor (ShellAppearance.EffectiveTabBarDisabledColor)
	Description = "Gets or sets the color of the disabled tabs in the tab bar when <c>ShellTabBarDisabledColor(...)</c> isn't set. Nothing else uses it. Set it on a tab, a flyout item or the Shell: a value on a page has no effect.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.UnselectedColorProperty), typeof(BindableObject),
	// MAUI's summary says that it is only the tab bar's
	Description = "Gets or sets the color of the unselected tabs at the top of the page. On a tab, a flyout item or the Shell, it also colors the unselected tabs in the tab bar when <c>ShellTabBarUnselectedColor(...)</c> isn't set, except on iOS 26 and Mac Catalyst. <see langword=\"null\"/> uses the value of the tab, the flyout item or the Shell that it is in, or else the platform's color.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarBackgroundColorProperty), typeof(BindableObject),
	// The tab bar never reads a page (Shell.WalkToPage goes from the flyout item to the tab only)
	Description = "Gets or sets the background color of the tab bar. Without it, the tab bar has the background of the navigation bar. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. iOS 26 and Mac Catalyst ignore it.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarForegroundColorProperty), typeof(BindableObject),
	// MAUI's summary doesn't say that only the selected tab uses it
	Description = "Gets or sets the color of the selected tab's icon in the tab bar, and of its title when <c>ShellTabBarTitleColor(...)</c> isn't set. Set it on a tab, a flyout item or the Shell: a value on a page has no effect.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarTitleColorProperty), typeof(BindableObject),
	// MAUI's summary doesn't say that only the selected tab uses it
	Description = "Gets or sets the color of the selected tab's title in the tab bar, and of its icon when <c>ShellTabBarForegroundColor(...)</c> isn't set. Set it on a tab, a flyout item or the Shell: a value on a page has no effect.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarUnselectedColorProperty), typeof(BindableObject),
	Description = "Gets or sets the color of the unselected tabs in the tab bar. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. On iOS 26, it colors only a disabled tab's icon. Mac Catalyst ignores it.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.TabBarDisabledColorProperty), typeof(BindableObject),
	Description = "Gets or sets the color of the disabled tabs in the tab bar. Set it on a tab, a flyout item or the Shell: a value on a page has no effect. On iOS 26, it colors only the title. On Mac Catalyst, it colors the icon and the title.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutBackdropProperty), typeof(BindableObject),
	// The flyout reads only the current flyout item and the Shell (Shell.WalkToPage), and Windows only the Shell
	Description = "Gets or sets the brush that covers the page while the flyout is open. Set it on the Shell. A <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> can have its own while it is current, but Windows ignores that one.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutWidthProperty), typeof(BindableObject),
	// The flyout reads only the current flyout item and the Shell (Shell.WalkToPage), and Android and Windows only the Shell
	Description = "Gets or sets the width of the flyout. Set it on the Shell. A <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> can have its own while it is current, but Android and Windows ignore that one. The default value, -1, keeps the platform's width.")]
[assembly: MarkupAttached(typeof(Shell), nameof(Shell.FlyoutHeightProperty), typeof(BindableObject),
	// The flyout reads only the current flyout item and the Shell (Shell.WalkToPage), and Android only the Shell
	Description = "Gets or sets the height of the flyout. Set it on the Shell. A <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> or <see cref=\"global::Microsoft.Maui.Controls.TabBar\"/> can have its own while it is current, but Android ignores that one. The default value, -1, keeps the platform's height.")]

[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.Icon),
	// .NET MAUI copies the first icon to FlyoutIcon only
	Description = "Gets or sets the icon of this item's tab. The flyout shows it too, unless <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.FlyoutIcon\"/> is set. When you change it later, set <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.FlyoutIcon\"/> too: the flyout keeps the first icon.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.FlyoutIcon),
	// MAUI's summary doesn't say what the flyout shows without it
	Description = "Gets or sets the icon of this item in the flyout. Without it, the flyout shows <see cref=\"global::Microsoft.Maui.Controls.BaseShellItem.Icon\"/>.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.IsEnabled),
	// Only a tab and a flyout item read it: the flyout asks the top item (Shell.OnFlyoutItemSelectedAsync)
	Description = "Gets or sets whether the user can select this item. Set it on a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/> to disable a tab, or on a <see cref=\"global::Microsoft.Maui.Controls.FlyoutItem\"/> to disable it in the flyout. A <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> doesn't disable its tab. <c>GoToAsync</c> still opens a disabled item.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.IsVisible),
	// MAUI's summary doesn't say what hiding does to navigation
	Description = "Gets or sets whether this item shows in the tab bar and the flyout. <c>GoToAsync</c> can't open a hidden item.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.FlyoutItemIsVisible),
	// MAUI's summary doesn't say what hiding does to navigation
	Description = "Gets or sets whether this item shows in the flyout. <c>GoToAsync</c> can still open it.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.BadgeText),
	// MAUI's summary doesn't say what an empty text shows, or which items show a badge
	Description = "Gets or sets the text of the badge on this item's tab. <c>\"\"</c> shows a dot and <see langword=\"null\"/> removes the badge. Windows shows a dot for text that isn't a number. It works on a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/>, and on a <see cref=\"global::Microsoft.Maui.Controls.ShellContent\"/> that isn't inside a <see cref=\"global::Microsoft.Maui.Controls.Tab\"/>. The flyout shows no badges.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.BadgeColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the background color of the badge on this item's tab. <see langword=\"null\"/> keeps the platform's color. iOS 26 and Mac Catalyst ignore it.")]
[assembly: MarkupSetter(typeof(BaseShellItem), nameof(BaseShellItem.BadgeTextColor),
	// MAUI's summary doesn't say what null does
	Description = "Gets or sets the text color of the badge on this item's tab. Without it, the badge has the platform's color. iOS 26 and Mac Catalyst ignore it.")]

[assembly: MarkupSetter(typeof(ShellGroupItem), nameof(ShellGroupItem.FlyoutDisplayOptions),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout shows one entry for this item, or one entry for each item inside it.")]

[assembly: MarkupSetter(typeof(ShellContent), nameof(ShellContent.ContentTemplate), ParameterName = "template",
	// MAUI's summary doesn't say when the page is created, or that Content is the other way
	Description = "Gets or sets the template that creates the page when it is shown first. Set either <c>ContentTemplate</c> or <c>Content</c>, not both.")]
[assembly: MarkupSetter(typeof(ShellContent), nameof(ShellContent.QueryString),
	// MAUI's summary doesn't say who gets the query or that values need encoding
	Description = "Gets or sets the query, for example <c>\"id=5&amp;name=Ann%20Lee\"</c>, that the page or its view model gets each time the content is selected. Encode the values with <see cref=\"global::System.Uri.EscapeDataString(string)\"/>.")]

[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.IsVisible),
	// MAUI's summary says "a value indicating whether"
	Description = "Gets or sets whether the back button in the navigation bar shows. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.Command),
	// MAUI's summary doesn't say that the page stays open, and Android's system back button isn't the button in the bar
	Description = "Gets or sets the command that runs when the user taps the back button in the navigation bar. .NET MAUI then doesn't go back itself. Android's system back button and back gesture don't run it.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.IconOverride),
	// MAUI's summary doesn't say what null does, or that Windows ignores it
	Description = "Gets or sets the icon to show instead of the back arrow. <see langword=\"null\"/> brings the arrow back. No effect on Windows.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.IsEnabled),
	// MAUI's summary doesn't mention the command
	Description = "Gets or sets whether the back button in the navigation bar works. With a <see cref=\"global::Microsoft.Maui.Controls.BackButtonBehavior.Command\"/>, its <c>CanExecute</c> must allow it too. Android's system back button still goes back.")]
[assembly: MarkupSetter(typeof(BackButtonBehavior), nameof(BackButtonBehavior.TextOverride),
	// MAUI's summary doesn't say that the text replaces the arrow on Android, or that Windows ignores it
	Description = "Gets or sets the text of the back button. On iOS, it stands next to the arrow when the title leaves room. On Android, it replaces the arrow, and only about four characters fit. <see langword=\"null\"/> brings the default back. No effect on Windows.")]

[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.AutomationId),
	// MAUI has no summary
	Description = "Gets or sets the id with which UI tests find the search box. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.CancelButtonColor),
	// Only iOS has a cancel button
	Description = "Gets or sets the color of the button that clears the search box, and of the Cancel button on iOS, except on iOS 26. <see langword=\"null\"/> keeps the platform's color.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearIcon),
	// MAUI's summary doesn't say that Windows ignores it
	Description = "Gets or sets the icon of the button that clears the search box. <see langword=\"null\"/> keeps the platform's icon. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearIconHelpText),
	// Only Android passes it to the screen reader, through the icon, and .NET MAUI copies it to the icon only when it's set after the icon
	Description = "Gets or sets the hint that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearIcon\"/>. Set it after the icon. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearIconName),
	// The same as ClearIconHelpText
	Description = "Gets or sets the name that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearIcon\"/>. Set it after the icon. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderCommand),
	// MAUI's summary doesn't say what the button is, or that the command shows and hides it
	Description = "Gets or sets the command that runs when the user taps the extra button in the empty search box. Its <c>CanExecute</c> shows and hides the button, through <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderEnabled\"/>. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderCommandParameter),
	// When it's set after the command, .NET MAUI asks CanExecute with CommandParameter instead
	Description = "Gets or sets the parameter for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderCommand\"/>. Set it before the command, or both in one call.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderEnabled),
	// MAUI's summary doesn't say what the button is, or that the command overwrites the value
	Description = "Gets or sets whether the empty search box shows an extra button, for example to scan a code. The default value is <see langword=\"false\"/>. <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderCommand\"/> overwrites it. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderHelpText),
	// Only Android passes it to the screen reader, through the icon
	Description = "Gets or sets the hint that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderIcon),
	// MAUI's summary doesn't say what the button is, or what null does
	Description = "Gets or sets the icon of the extra button in the empty search box. Without an icon, iOS shows a bookmark and Android shows no button. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ClearPlaceholderName),
	// The same as ClearPlaceholderHelpText
	Description = "Gets or sets the name that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ClearPlaceholderIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.Command),
	// MAUI's summary doesn't say that a picked result runs it too, what it gets, or that CanExecute turns the search box off
	Description = "Gets or sets the command that runs when the user confirms the search or picks a result. It gets <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.CommandParameter\"/>, not the query. Its <c>CanExecute</c> turns the search box on and off: if it refuses an empty query that it gets as the parameter, the user can't type.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.CommandParameter),
	// Developers expect the query here
	Description = "Gets or sets the parameter for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.Command\"/>. It isn't the query: bind it to <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.Query\"/> for that.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.FontAutoScalingEnabled),
	// MAUI has no summary
	Description = "Gets or sets whether the text follows the text size of the system's settings. The default value is <see langword=\"true\"/>. No effect on Android, where the text always does.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.IsSearchEnabled),
	// MAUI's summary doesn't say that the command overwrites the value
	Description = "Gets or sets whether the user can type in the search box. The default value is <see langword=\"true\"/>. The <c>CanExecute</c> of <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.Command\"/> overwrites it.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ItemsSource),
	// MAUI's summary doesn't say what else the results need
	Description = "Gets or sets the search results. They show while <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ShowsResults\"/> is <see langword=\"true\"/>. A binding needs <see cref=\"global::Microsoft.Maui.Controls.BindingMode.OneWay\"/> to show new results: the default is <see cref=\"global::Microsoft.Maui.Controls.BindingMode.OneTime\"/>.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ItemTemplate), ParameterName = "template")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.Keyboard),
	// MAUI's summary doesn't say what null does, or that Windows ignores it
	Description = "Gets or sets the on-screen keyboard for the search box. <see langword=\"null\"/> brings back the default one. No effect on Windows.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.Query),
	// MAUI's summary doesn't say who changes it
	Description = "Gets or sets the text in the search box. .NET MAUI updates it while the user types.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.QueryIcon),
	// MAUI's summary says "the icon displayed for the search query"
	Description = "Gets or sets the icon of the search box, which is a magnifier by default. Windows shows only an image file.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.QueryIconHelpText),
	// Only Android passes it to the screen reader, through the icon
	Description = "Gets or sets the hint that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.QueryIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.QueryIconName),
	// The same as QueryIconHelpText
	Description = "Gets or sets the name that Android's screen reader reads out for <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.QueryIcon\"/>. No effect on other platforms.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.SearchBoxVisibility),
	// MAUI's summary doesn't say what the values do
	Description = "Gets or sets whether the search box always shows (the default), collapses or is hidden. On iOS and Mac Catalyst, a collapsed one shows at first and hides when the user scrolls down the page. On Android, it is a search button. Windows never collapses it.")]
[assembly: MarkupSetter(typeof(SearchHandler), nameof(SearchHandler.ShowsResults),
	// MAUI's summary doesn't say where the results come from, or that they're off by default
	Description = "Gets or sets whether <see cref=\"global::Microsoft.Maui.Controls.SearchHandler.ItemsSource\"/> shows as a list of results under the search box. The default value is <see langword=\"false\"/>.")]
[assembly: GenerateMarkupExtensions(typeof(Picker))]
[assembly: GenerateMarkupExtensions(typeof(DatePicker))]
[assembly: GenerateMarkupExtensions(typeof(TimePicker))]
