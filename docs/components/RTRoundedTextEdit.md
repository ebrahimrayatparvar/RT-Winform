# RTRoundedTextEdit
Custom rounded editor chrome around a native TextBox. Supports Text, PlaceholderText, ReadOnly, password masking, focus color and Invalid state. Native IME and clipboard remain available. Not a replacement for every TextBox API.
```csharp
var edit = new RTRoundedTextEdit { CornerRadius = 12, PlaceholderText = "Search" };
```