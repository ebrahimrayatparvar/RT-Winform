# RTXYChartControl

True numeric-X chart for telemetry, time series and scientific data. `RTXYPoint.X` and `.Y` are both numeric; custom `XFormatter`/`YFormatter` can display timestamps or engineering units. Mouse-wheel zoom, explicit X ranges, hit testing, tooltips, point clicks, live `AppendPoint` and render decimation are built in.

```csharp
chart.XFormatter = x => DateTime.FromOADate(x).ToString("HH:mm");
chart.SetSeries(new[] { new RTXYSeries("Temperature", points) });
chart.MaxRenderPoints = 1500;
```

Decimation limits rendered points without mutating the original series.
