# Multi-dimensional RTPivotDesigner<T>

![Concept illustration](../images/RTPivotDesignerMulti.svg)

The designer now allows multiple row dimensions, multiple column dimensions and multiple numeric values. It uses `RTPivotMatrix`, supports calculated values, grand totals, axis swapping, and JSON layout persistence.

```csharp
designer.Bind(rows, fields);
designer.SetCalculatedValues(new[] {
    new RTPivotCalculatedValue("margin","Margin", values =>
        values["revenue"] is decimal r && values["cost"] is decimal c ? r-c : null)
});
string layout = designer.CaptureLayout();
designer.RestoreLayout(layout);
```


## Typed filters

The designer accepts `RTFilter` conditions against any declared pivot field. Filter values remain typed and are evaluated before the matrix is built. Active filters and values are persisted in the designer JSON layout.

```csharp
designer.SetFilters(new[] {
    new RTFilter("region", RTFilterOperator.Equals, "North"),
    new RTFilter("total", RTFilterOperator.GreaterOrEqual, 500m)
});
```

The filter button opens `RTPivotFilterDialog`; `FilteredRowCount` reports the number of source records used by the current matrix.
