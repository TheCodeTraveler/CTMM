# .NET MAUI behavior that the device tests pin

Each test passes only as long as .NET MAUI behaves as the row says. When one fails after a .NET MAUI update, its message says what to remove.

| .NET MAUI today | What depends on it in Markup | Test |
|---|---|---|
| `TextTransform` changes the text of a two-way bound view model, also when nobody types | Remarks of `Uppercase` and `Lowercase` for text inputs, and of `TextTransform` | `TextTransformTests.MauiBehavior_UppercaseOnATwoWayBoundEntry_StillChangesTheViewModelWithoutTyping` |
| The same when the `Entry` is shown with a value, but not on Windows, where the view model keeps its text | Nothing in the code. Apps can store different texts on Windows and on a phone | `TextTransformTests.MauiBehavior_UppercaseOnAnEntryShownWithAValue_StillChangesTheViewModelExceptOnWindows` |
| `TextTransform` ignores the app's language: a Turkish i becomes I | The same remarks, and those for `SearchHandler` | `TextTransformTests.MauiBehavior_UppercaseOnAnEntryInTurkish_StillWritesIWithoutADot` |
