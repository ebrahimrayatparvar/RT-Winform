# RTPivotGrid

![Concept preview](../images/RTPivotGrid.svg)

Sparse virtual pivot aggregation with multiple row/column dimensions, multiple measures, calculated values, grand totals, typed filters, JSON layout persistence and drill-down to original records.

## Drill-down

Double-clicking a value cell raises `DrillDownRequested`. The event contains the logical row/column keys and the original source records behind the cell. Grand-total rows/columns resolve to the matching complete record set.

```csharp
pivot.DrillDownRequested += (_, e) => {
    var records = e.Records;
};

var rows = pivot.DrillDown("North", "2026");
```

`RTPivotMatrix` configures the same drill-down index for multidimensional pivots, so `RTPivotWorkspace<T>` can show its detail grid for both simple and multi-dimensional layouts.

## Filters and persistent layout

`RTPivotDesigner<T>` accepts `RTFilter` conditions using the same typed operators as RTGrid.

```csharp
pivotDesigner.SetFilters(new[] {
    new RTFilter("region", RTFilterOperator.Equals, "North"),
    new RTFilter("date", RTFilterOperator.GreaterOrEqual,
        new DateTime(2026, 1, 1))
});

string layout = pivotDesigner.CaptureLayout();
// row/column/value fields, aggregate, totals and filters
pivotDesigner.RestoreLayout(layout);
```

The built-in Filters button opens a typed filter editor. `FilteredRowCount` reports the number of source records used after filters.

## Export

Because `RTPivotGrid` derives from `RTGridControl`, the shared export facade can write the visible pivot directly:

```csharp
RTGridExportService.SaveXlsx("pivot.xlsx", pivot);
RTGridExportService.SaveCsv("pivot.csv", pivot);
RTGridExportService.SavePdf("pivot.pdf", pivot);
```

Export stays in `RT.WinForms.Export`; the Pivot assembly does not take an export dependency.

Sum, Count, Average, Min and Max are supported. `BindMulti` can use an independent aggregate for every measure.
