# RTChartControl

![Concept preview](../images/RTChartControl.svg)

Owner-drawn multi-series Bar, StackedBar, Line, Area, Scatter, Pie, Doughnut and HorizontalBar charts. The control now supports point hit testing, hover tooltips, `PointClicked`/`PointHovered`, wheel zoom and `ResetZoom`, plus `AppendPoint` for bounded live streams. `MaxVisiblePoints` can cap retained live points. StackedBar supports positive and negative cumulative series. `RTChartToolBar` exposes reset zoom, clipboard copy, PNG and JPEG export.

```csharp
chart.PointClicked += (_, e) => OpenDetails(e.Hit.Point);
chart.AppendPoint("Revenue", new RTChartPoint("May", 260), maximumPoints: 1000);
chart.ResetZoom();
```
