# RTNestedGridSource
Expandable grouping across up to 16 columns, with count and optional typed summary values per group. Use a string column for group labels. Recreate the view after changes to the underlying source. Group summaries are calculated on demand; use modest group sizes until caching is implemented.

```csharp
var view = new RTNestedGridSource(source, new[] { "Region", "Product" }, "Region",
    new[] { new RTGroupSummary("Total", RTSummaryKind.Sum) });
grid.SetSource(view, columns);
grid.CellDoubleClick += (_, e) => { if(e.RowIndex >= 0 && view.IsGroupRow(e.RowIndex)) { view.Toggle(e.RowIndex); grid.RefreshRows(); } };
```
