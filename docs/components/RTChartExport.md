# RTChartExport and RTChartToolBar

![Concept illustration](../images/RTChartExport.svg)

Both chart controls now expose `Title`, `XAxisTitle` and `YAxisTitle`. `RTChartControl` can optionally draw point values. `RTChartExport` renders chart controls to PNG/JPEG or the clipboard; `RTChartToolBar` provides Reset zoom, Copy and Save PNG commands.

```csharp
chart.Title = "Revenue trend";
chart.XAxisTitle = "Month";
chart.YAxisTitle = "USD";
toolbar.Attach(chart);
RTChartExport.WritePng(stream, chart, 2f);
```
