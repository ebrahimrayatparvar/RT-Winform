# RTGroupedGridSource

Single-level expandable grouping adapter retained for simple scenarios.

```csharp
var grouped = new RTGroupedGridSource(source, "Region");
grid.SetSource(grouped, columns);
```

For nested multi-column groups with group summaries use [RTNestedGridSource](RTNestedGridSource.md) or `RTGridView<T>.SetGroups`. Split and inline master-detail are provided by `RTMasterDetailView` and `RTInlineDetailSource`.
