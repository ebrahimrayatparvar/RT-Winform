# RTGridLayout
Capture column order, width, visibility and freezing to JSON and restore it on the UI thread. Unknown column keys are ignored; save separately per view. Restore can fail for incompatible native frozen-column combinations; validate external layouts before applying.

```csharp
File.WriteAllText("layout.json", RTGridLayout.Capture(grid));
RTGridLayout.Restore(grid, File.ReadAllText("layout.json"));
```