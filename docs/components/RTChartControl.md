# RTChartControl
Owner-drawn bar, line, area, pie and indexed scatter charts with theme colors. Set Kind and SetPoints. Negative values work in Cartesian charts; pie ignores nonpositive values. Scatter uses indexed X coordinates. Legends, arbitrary X values, hit testing, zoom, decimation and live data streaming remain pending.
```csharp
chart.Kind = RTChartKind.Line;
chart.SetPoints(new[] { new RTChartPoint("Jan", 120), new RTChartPoint("Feb", 180) });
```