# RTPivotMatrix

Multi-level pivot builder for `RTPivotGrid`. Supply multiple typed row dimensions, multiple column dimensions, base measures and optional calculated measures. Dimension captions are composed hierarchically and dates follow the active display calendar while underlying source values stay typed.

```csharp
RTPivotMatrix.Bind(pivot, rows,
    new[] { new RTPivotDimension<Sale>("region","Region",x=>x.Region),
            new RTPivotDimension<Sale>("city","City",x=>x.City) },
    new[] { new RTPivotDimension<Sale>("year","Year",x=>x.Date.Year),
            new RTPivotDimension<Sale>("month","Month",x=>x.Date.Month) },
    new[] { new RTPivotValue<Sale>("sales","Sales",x=>x.Total),
            new RTPivotValue<Sale>("cost","Cost",x=>x.Cost) },
    new[] { new RTPivotCalculatedValue("margin","Margin",v => (v["sales"]??0)-(v["cost"]??0)) });
```

Calculated measures receive the already aggregated base-measure dictionary for each pivot intersection or total.
