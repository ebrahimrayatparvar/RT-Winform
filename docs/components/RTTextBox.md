# RTTextBox

![Concept preview](../images/RTTextBox.svg)

Lightweight theme-aware native TextBox for applications that want Windows text editing semantics, IME, clipboard and selection behavior with global RT colors.

For rounded chrome, prefix/suffix actions and validation visuals use [RTRoundedTextEdit](RTRoundedTextEdit.md).

```csharp
var editor = new RTTextBox { PlaceholderText = "Search...", Width = 220 };
editor.TextChanged += (_, _) => Console.WriteLine(editor.Text);
```
