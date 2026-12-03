# RTChartControl

![Concept preview](../images/RTChartControl.svg)

Owner-drawn multi-series charts with Bar, Line, Area, Scatter, Pie, Doughnut and HorizontalBar modes. Series support names, optional colors and legends. `SetPoints` remains the simple single-series API; `SetSeries` enables dashboards with multiple data sets.

```csharp
chart.Kind = RTChartKind.Line;
chart.SetSeries(new[] {
    new RTChartSeries("Revenue", revenue),
    new RTChartSeries("Cost", cost, Color.IndianRed)
});
```

The illustration is a conceptual reference, not a runtime screenshot.
