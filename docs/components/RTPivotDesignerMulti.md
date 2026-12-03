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
