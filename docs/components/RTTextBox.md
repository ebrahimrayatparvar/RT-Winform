# RTTextBox

![Concept preview](../images/RTTextBox.svg)
Native TextBox with global theme colors. Supports Text, TextChanged, PlaceholderText, MaxLength, ReadOnly and UseSystemPasswordChar.

```csharp
var editor = new RTTextBox { PlaceholderText = "Search...", Width = 220 };
editor.TextChanged += (_, _) => Console.WriteLine(editor.Text);
```
Rounded borders, prefix/suffix icons and validation visuals are planned. Native IME and selection are retained.