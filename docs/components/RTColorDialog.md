# RTColorDialog

![Concept preview](../images/RTColorDialog.svg)
Native color selection adapter. Returns false on cancel and preserves initial color. Custom themed dialog is planned.
```csharp
if (RTColorDialog.TrySelect(this, Color.Blue, out var color)) BackColor = color;
```