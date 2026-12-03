# RTInlineDetailSource
Displays expandable detail records immediately beneath each master record in the same virtual grid. Detail sources must expose the same column keys and compatible types, with a string label column. Use a stable master view; recreate the source after filtering or sorting. This is flattened inline detail, not independently nested child grid controls.

```csharp
var view = new RTInlineDetailSource(master, row => GetDetails(row), "Name");
grid.SetSource(view, columns);
grid.CellDoubleClick += (_, e) => { if(e.RowIndex >= 0 && !view.IsDetailRow(e.RowIndex)) { view.Toggle(e.RowIndex); grid.RefreshRows(); } };
```
