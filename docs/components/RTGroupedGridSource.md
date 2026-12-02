# RTGroupedGridSource
Read-only snapshot of a source grouped by one column, with expandable header rows and group counts. Recreate after sorting/filtering or mutating the original source. Bind with a string/object grouping column to display header labels.

```csharp
var grouped = new RTGroupedGridSource(source, "Region");
grid.SetSource(grouped, columns);
grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && grouped.IsGroupRow(e.RowIndex)) { grouped.Toggle(e.RowIndex); grid.RefreshRows(); } };
```
Nested groups, group sum footer, custom painting and master-detail remain pending.