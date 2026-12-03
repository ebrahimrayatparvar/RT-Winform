# RTPivotWorkspace<T>

![Concept illustration](../images/RTPivotWorkspace.svg)

Combines the multi-dimensional field designer, pivot grid and an integrated drill-down data grid. Double-clicking a pivot value opens the original source records below the pivot. The drill-down panel can be closed or disabled, and the designer layout can be persisted as JSON.

```csharp
workspace.Bind(
    orders,
    pivotFields,
    detailSelectors,
    detailColumns);

workspace.SetCalculatedValues(calculatedValues);
File.WriteAllText("pivot-layout.json", workspace.CaptureLayout());
```

The workspace keeps drill-down records typed as `T`; no reflection-based object mapping is required.


The workspace forwards `SetFilters`, `ClearFilters`, `Filters` and `FilteredRowCount` to its embedded designer. Filters are included in `CaptureLayout()` / `RestoreLayout()`.

The embedded `Pivot` and `DrillDownGrid` are normal RT grids and can be exported through `RTGridExportService`.
