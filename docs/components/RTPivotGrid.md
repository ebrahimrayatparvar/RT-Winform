# RTPivotGrid
A sparse in-memory aggregation engine displayed through RTGridControl. One string row dimension, one string column dimension, and one decimal measure. Supports Sum, Count, Average, Min and Max; configurable column count limit.

```csharp
pivot.Bind(orders, o=>o.Region, o=>o.Product, o=>o.Total, RTPivotAggregate.Sum);
```
Use stable invariant keys. Date dimension grouping, display formatting, multi-level dimensions, field drag/drop, totals, drill-down and calculated fields are pending.