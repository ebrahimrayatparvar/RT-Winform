# RTColorDialog

![Concept preview](../images/RTColorDialog.svg)

Themed RT color selection dialog backed by `RTColorPicker`. It respects RT direction settings, returns false on cancel and preserves the initial color.

```csharp
if (RTColorDialog.TrySelect(this, Color.Blue, out var color))
    BackColor = color;
```
