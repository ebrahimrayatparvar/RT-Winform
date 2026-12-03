# RTFontDialog

![Concept preview](../images/RTFontDialog.svg)
Native font selector. Returns null on cancel; caller owns the returned font and must dispose it. Custom themed dialog is planned.
```csharp
using var selected = RTFontDialog.Select(this, Font);
```