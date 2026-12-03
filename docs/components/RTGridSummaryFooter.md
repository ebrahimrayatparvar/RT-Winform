# RTGridSummaryFooter and RTGridLayoutStore

![Concept illustration](../images/RTGridSummaryFooter.svg)

`RTGridSummaryFooter` paints Count/Sum/Average/Minimum/Maximum summaries aligned with the actual visible grid columns and tracks horizontal scrolling, column widths and order. Aggregate scanning is bounded by default for very large sources.

`RTGridLayoutStore` keeps multiple named column layouts and can serialize them to JSON.

```csharp
var footer = new RTGridSummaryFooter { Dock = DockStyle.Bottom };
footer.Attach(grid, source, new[] {
    new RTGridSummaryItem("Id", RTSummaryKind.Count, "N0", "Rows"),
    new RTGridSummaryItem("Total", RTSummaryKind.Sum, "N2", "Total")
});

var layouts = new RTGridLayoutStore();
layouts.Capture("Accounting", grid);
layouts.Capture("Compact", grid);
layouts.Save("grid-layouts.json");
```
