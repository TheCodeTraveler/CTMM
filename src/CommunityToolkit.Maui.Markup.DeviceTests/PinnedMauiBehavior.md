# .NET MAUI behavior that the device tests pin

Each test passes only as long as .NET MAUI behaves as the row says. When one fails after a .NET MAUI update, its message says what to remove. If it still passes on another platform, keep the text and the test, and limit both to the platforms that still behave this way.

| .NET MAUI today | What depends on it in Markup | Test |
|---|---|---|
| `TextTransform` changes the text of an `Entry`, and with it a two-way bound view model, also when nobody types | The remarks of `Uppercase` and `Lowercase` in `InputViewExtensions.cs`, and the description of `InputView.TextTransform` in `MarkupSetters.cs` | `TextTransformTests.MauiBehavior_UppercaseOnATwoWayBoundEntry_StillChangesTheViewModelWithoutTyping` |
| `TextTransform` ignores the app's language: a Turkish i becomes I | The remarks of `Uppercase` and `Lowercase` for text inputs, `Button`, `Label`, `RadioButton`, `SearchHandler` and `Span`, and the same description | `TextTransformTests.MauiBehavior_UppercaseOnAnEntryInTurkish_StillWritesIWithoutADot` |
