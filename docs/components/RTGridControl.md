# RTGridControl

![Concept preview](../images/RTGridControl.svg)

Virtual-mode themed DataGridView foundation. `RTGridColumn` now supports width/minimum width, visible/frozen/read-only state, resizing, number/date format strings, null display values, tooltips and cell/header alignment in addition to key, caption and value type.

```csharp
var total = new RTGridColumn("Total", "Total", typeof(decimal), 130) {
    Format = "N2",
    Alignment = DataGridViewContentAlignment.MiddleRight,
    HeaderAlignment = DataGridViewContentAlignment.MiddleCenter,
    Frozen = true
};
```

Columns can still be reordered, hidden/shown with the chooser and replaced by repository editors.
