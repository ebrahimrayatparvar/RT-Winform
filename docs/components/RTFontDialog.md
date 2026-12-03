# RTFontDialog

![Concept preview](../images/RTFontDialog.svg)

Themed RT font selection dialog backed by `RTFontPicker`. It respects RTL settings. The caller owns the returned Font and must dispose it.

```csharp
using var selected = RTFontDialog.Select(this, Font);
```
