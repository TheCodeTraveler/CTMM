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

// The page types below are generated whole too. These rows only replace a MAUI summary that is missing or wrong.
[assembly: MarkupSetter(typeof(ContentPage), nameof(ContentPage.HideSoftInputOnTapped),
	// MAUI's summary says "anywhere" and doesn't say which platforms do it
	Description = "Gets or sets whether tapping outside a text field hides the keyboard. It has no effect on Windows.")]
[assembly: MarkupSetter(typeof(NavigationPage), nameof(NavigationPage.BarBackground),
	// MAUI's summary doesn't say which of the two bar backgrounds wins
	Description = "Gets or sets the brush that paints the navigation bar's background. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.NavigationPage.BarBackgroundColor\"/>.")]
[assembly: MarkupSetter(typeof(NavigationPage), nameof(NavigationPage.BarTextColor),
	// MAUI's summary says that it is the text, not its color
	Description = "Gets or sets the color of the title in the navigation bar. On iOS, Mac Catalyst and Android, the back button and other icons use it too when no icon color is set.")]
[assembly: MarkupSetter(typeof(TabbedPage), nameof(TabbedPage.BarBackground),
	// MAUI's summary doesn't say which of the two bar backgrounds wins
	Description = "Gets or sets the brush that paints the tab bar's background. When it is set, it wins over <see cref=\"global::Microsoft.Maui.Controls.TabbedPage.BarBackgroundColor\"/>.")]
[assembly: MarkupSetter(typeof(FlyoutPage), nameof(FlyoutPage.IsPresented),
	// MAUI's summary doesn't say when it throws
	Description = "Gets or sets whether the flyout is open. <see langword=\"false\"/> throws <see cref=\"global::System.InvalidOperationException\"/> while the flyout and the detail page stand side by side, which <see cref=\"global::Microsoft.Maui.Controls.FlyoutPage.FlyoutLayoutBehavior\"/> can cause on any device but a phone. To keep a view model in sync when the user opens or closes the flyout, bind it with <see cref=\"global::Microsoft.Maui.Controls.BindingMode.TwoWay\"/>: the default is one-way.")]
[assembly: MarkupSetter(typeof(FlyoutPage), nameof(FlyoutPage.IsGestureEnabled),
	// MAUI's summary doesn't say that Windows ignores it
	Description = "Gets or sets whether a swipe opens the flyout. It has no effect on Windows.")]
[assembly: MarkupSetter(typeof(FlyoutPage), nameof(FlyoutPage.FlyoutLayoutBehavior),
	// MAUI's summary doesn't say what the values choose between
	Description = "Gets or sets whether the flyout stands side by side with the detail page or opens over it. A phone always opens it over the detail page. The default value is <see cref=\"global::Microsoft.Maui.Controls.FlyoutLayoutBehavior.Default\"/>, which shows them side by side in landscape.")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.ItemsSource),
	// MAUI has no summary for it
	Description = "Gets or sets the items to create one page each for. It replaces the pages added with <c>Children</c>. <see langword=\"null\"/> removes the pages and lets <c>Children</c> add pages again. Set <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.ItemTemplate\"/> too, before the page is shown: .NET MAUI can't show the pages that it creates without a template, and throws <see cref=\"global::System.InvalidCastException\"/>.")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.ItemTemplate), ParameterName = "template",
	// Without a template, MAUI creates pages that crash the app when they show
	RejectsNull = true,
	// MAUI has no summary for it
	Description = "Gets or sets the template that creates the page for each item of <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.ItemsSource\"/>. The template must create a <see cref=\"global::Microsoft.Maui.Controls.ContentPage\"/> or another page that .NET MAUI can show.")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.SelectedItem),
	// MAUI has no summary for it
	Description = "Gets or sets the item of <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.ItemsSource\"/> whose page is shown. Without <c>ItemsSource</c>, use <see cref=\"global::Microsoft.Maui.Controls.MultiPage{T}.CurrentPage\"/> instead.")]
[assembly: MarkupSetter(typeof(MultiPage<Page>), nameof(MultiPage<Page>.CurrentPage),
	// MAUI has no summary for it
	Description = "Gets or sets the page that is shown. It has to be one of the pages in <c>Children</c>, not a page inside a tab's <c>NavigationPage</c>. Set it after adding the pages: adding a page makes .NET MAUI go back to the first one when the current page isn't a child yet.")]

// Obsolete in .NET MAUI. Strings, because nameof() of an obsolete property fails the build
[assembly: MarkupSkip(typeof(Page), "IsBusy")]
[assembly: MarkupSkip(typeof(Page), "ContainerArea")]

// The generator has no summary for an attached property
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.BackButtonTitleProperty), typeof(Page),
	Description = "Gets or sets the text of the back button. On iOS and Mac Catalyst, set it on the page that the button goes back to, and the button shows it. On Android, set it on the page that shows the button: a screen reader reads it, unless the back button accessibility label is set, but it isn't shown. Windows ignores it. <see langword=\"null\"/> keeps the default text.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.BackButtonAccessibilityLabelProperty), typeof(Page),
	Description = "Gets or sets the text that a screen reader reads for the back button. Set it on the page that shows the button. On iOS and Mac Catalyst, .NET MAUI 11.0.20 and earlier use the text of the page that the button goes back to instead (dotnet/maui#41703, fixed for a later release). <see langword=\"null\"/> keeps the default text.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.HasNavigationBarProperty), typeof(Page),
	Description = "Gets or sets whether the navigation bar shows while this page is the current page of a <c>NavigationPage</c>. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.HasBackButtonProperty), typeof(Page),
	Description = "Gets or sets whether the back button shows while this page is the current page of a <c>NavigationPage</c>. The default value is <see langword=\"true\"/>.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.TitleIconImageSourceProperty), typeof(Page),
	Description = "Gets or sets the icon in the navigation bar while this page is the current page of a <c>NavigationPage</c>. On Android and Windows, it shows beside the title. On iOS and Mac Catalyst, it replaces the title. <see langword=\"null\"/> removes it.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.IconColorProperty), typeof(Page),
	// iOS and Mac Catalyst read only the page's value (NavigationViewHandlerToolbarHelper in .NET MAUI)
	Description = "Gets or sets the color of the back button and other icons in the navigation bar while this page is current. With <see langword=\"null\"/>, iOS, Mac Catalyst and Android use the <c>NavigationPage</c>'s <c>BarTextColor</c> when it is set, and otherwise the default color. Windows uses the default color. On Android and Windows, you can also set it on the <c>NavigationPage</c>, and the page's value wins.")]
[assembly: MarkupAttached(typeof(NavigationPage), nameof(NavigationPage.TitleViewProperty), typeof(Page),
	Description = "Gets or sets the view that replaces the title while this page is the current page of a <c>NavigationPage</c>. <see langword=\"null\"/> brings the title back.")]
[assembly: MarkupAttached(typeof(TabbedPage), nameof(TabbedPage.BadgeTextProperty), typeof(Page),
	Description = "Gets or sets the text of the badge on this page's tab. <c>\"\"</c> shows a dot and <see langword=\"null\"/> removes the badge. Windows shows a dot for text that isn't a number. It works only on a direct child of a <c>TabbedPage</c>.")]
[assembly: MarkupAttached(typeof(TabbedPage), nameof(TabbedPage.BadgeColorProperty), typeof(Page),
	Description = "Gets or sets the background color of the badge on this page's tab. <see langword=\"null\"/> keeps the platform's color. iOS 18 and Mac Catalyst 18 or later can ignore it.")]
[assembly: MarkupAttached(typeof(TabbedPage), nameof(TabbedPage.BadgeTextColorProperty), typeof(Page),
	Description = "Gets or sets the text color of the badge on this page's tab. <see langword=\"null\"/> keeps the platform's color. iOS 18 and Mac Catalyst 18 or later can ignore it.")]

[assembly: GenerateMarkupExtensions(typeof(Page))]
[assembly: GenerateMarkupExtensions(typeof(ContentPage))]
[assembly: GenerateMarkupExtensions(typeof(NavigationPage))]
// MultiPage<Page>, because a method can't take MultiPage<T>, and TabbedPage derives from MultiPage<Page>
[assembly: GenerateMarkupExtensions(typeof(MultiPage<Page>))]
[assembly: GenerateMarkupExtensions(typeof(TabbedPage))]
[assembly: GenerateMarkupExtensions(typeof(FlyoutPage))]