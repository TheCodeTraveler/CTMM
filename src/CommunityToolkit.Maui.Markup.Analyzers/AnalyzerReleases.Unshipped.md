### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|--------------------
MCTM001 | Usage    | Error    | Typed binding's BindingContext can never be the getter's type
MCTM002 | Usage    | Error    | DataTemplate subclass's typed binding can never take the items it's given
MCTM003 | Usage    | Warning  | Markup method sets a property that the control hides
MCTM007 | Usage    | Info     | Object initializer sets properties that have a Markup method
MCTM008 | Usage    | Error    | Typed binding's getter returns the item itself, which can't be written back
MCTM010 | Usage    | Warning  | Typed binding writes back to its source, but can't
