# RTGridControl

Read-only virtual-mode DataGridView with a pluggable source, typed columns, calendar-aware cell display, native column reordering, freezing, visibility and a column chooser. No per-cell editor controls are created.

```csharp
var data = new RTMemoryGridSource<Order>(orders,
    new Dictionary<string,Func<Order,object?>> {
        ["Date"] = o => o.Date, ["Total"] = o => o.Total });
var grid = new RTGridControl { Dock = DockStyle.Fill };
grid.SetSource(data, new[] {
    new RTGridColumn("Date", "Order date", typeof(DateTime)),
    new RTGridColumn("Total", "Total", typeof(decimal)) });
data.ApplyQuery(o => o.Total > 100, (a,b) => a.Date.CompareTo(b.Date));
grid.RefreshRows();
var sum = data.Summarize("Total", RTSummaryKind.Sum);
```

Sources must provide fast synchronous indexed reads; use an external cached paging adapter for remote data. The in-memory adapter stores row indices and assumes the original list is not mutated while in use. Sorting and filtering are explicit typed operations, not yet header popup UI. GroupCounts is an aggregation API, not a grouped visual layout. Master-detail, inline editing, group/summary rows, multi-column filter UI, async paging, layout persistence and export are pending. Calendar display does not change underlying DateTime values. Benchmarks and Windows validation are pending.