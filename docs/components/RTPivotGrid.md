# RTPivotGrid

![Concept preview](../images/RTPivotGrid.svg)

Pivot aggregation grid supporting Sum, Count, Average, Min and Max. BindAdvanced adds multiple measures, per-row totals and a grand-total row while preserving the original single-measure Bind API.

```csharp
pivot.BindAdvanced(rows, x => x.Region, x => x.Month, new[] {
    new RTPivotMeasure<Sale>("sales", "Sales", x => x.Total),
    new RTPivotMeasure<Sale>("qty", "Quantity", x => x.Quantity, RTPivotAggregate.Sum)
});
```

The illustration is a conceptual reference, not a runtime screenshot.
