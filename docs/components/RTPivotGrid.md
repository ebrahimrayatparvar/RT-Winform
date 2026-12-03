# RTPivotGrid

![Concept preview](../images/RTPivotGrid.svg)

Sparse pivot aggregation with multiple measures, row totals, grand total and drill-down to original records. Double-clicking a value cell raises `DrillDownRequested`; `DrillDown(rowKey,columnKey)` can also be called directly. Sum, Count, Average, Min and Max are supported.


`BindMulti` accepts independent aggregates per measure. A single pivot can therefore show, for example, Revenue=Sum, Orders=Count and Price=Average at the same time:

```csharp
pivot.BindMulti(rows, x => x.Region, x => x.Month, new[] {
    ("Revenue", (Func<Order,decimal>)(x => x.Total), RTPivotAggregate.Sum),
    ("Orders", x => 1m, RTPivotAggregate.Count),
    ("Average", x => x.Total, RTPivotAggregate.Average)
});
```
