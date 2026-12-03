# Computed grid columns and persistent selection

![Concept illustration](../images/RTComputedGridSource.svg)

`RTComputedGridSource` decorates any `IRTGridSource` with unbound values evaluated on demand. Per-column caching is optional and can be invalidated globally, by row or by computed column.

`RTSelectableGridSource` keeps selected row identities separately from the data. `RTGridSelectionController.Bind` adds a checkbox column and header Select All/Clear behavior without copying the underlying rows.

```csharp
var computed = new RTComputedGridSource(source, new[] {
    new RTComputedColumn(
        "Total",
        typeof(decimal),
        (row, src) =>
            (decimal)src.GetValue(row, "Quantity")! *
            (decimal)src.GetValue(row, "UnitPrice")!)
});

var controller = RTGridSelectionController.Bind(
    grid,
    computed,
    computed.ExtendColumns(columns),
    identity: row => computed.GetValue(row, "Id")!);

controller.Source.Invert();
```

When base values change, invalidate affected computed rows before refreshing the grid.
