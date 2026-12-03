# RTGridControl

![Concept preview](../images/RTGridControl.svg)

Virtual-mode themed DataGridView foundation. `RTGridColumn` supports width/minimum width, visible/frozen/read-only state, resizing, number/date format strings, null display values, tooltips and cell/header alignment.

The grid now applies density-aware row/header heights, themed alternating rows, modern horizontal grid lines, padded cells, accent selection and bold semantic headers. These can be tuned through `AlternatingRows`, `ModernGridLines`, `RowHeight` and `HeaderHeight`.

```csharp
var total = new RTGridColumn("Total", "Total", typeof(decimal), 130) {
    Format = "N2",
    Alignment = DataGridViewContentAlignment.MiddleRight,
    HeaderAlignment = DataGridViewContentAlignment.MiddleCenter,
    Frozen = true
};
grid.SetSource(source, columns);
grid.ShowColumnManager(this);
```

[RTGridColumnManager](RTGridColumnManager.md) edits visibility, display order, frozen state and width in one dialog. `ShowColumnChooser` remains available for a lightweight visibility-only workflow.
