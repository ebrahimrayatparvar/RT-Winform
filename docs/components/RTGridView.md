# RTGridView<T>

![Concept preview](../images/RTGridView.svg)

Composite virtual grid with quick search, typed filters, Excel-like distinct-value selection, Shift-click multi-column sorting, multi-column expandable grouping, conditional formatting, summary footer and layout retention. Right-click a column header for filter/group commands.

```csharp
var view = new RTGridView<Order>();
view.Bind(orders, selectors, columns);
view.SetGroups(new[] { "Region", "Category" });
view.SetSummary("Total", RTSummaryKind.Sum);
view.SearchText = "active";
```

Distinct-value selection is capped to 5,000 visible values per dialog. For very large remote data sets, use server-side filtering with RTAsyncGridSource.
