# RTPivotDesigner<T>

Interactive Pivot field selector. Bind typed field metadata; users choose row/column dimensions, check one or more numeric measures, select an aggregate and rebuild the embedded `RTPivotGrid`.

```csharp
pivotDesigner.Bind(rows, new[] {
    new RTPivotField<Sale>("Region","Region",typeof(string),x=>x.Region),
    new RTPivotField<Sale>("Month","Month",typeof(string),x=>x.Month),
    new RTPivotField<Sale>("Total","Total",typeof(decimal),x=>x.Total)
});
```
