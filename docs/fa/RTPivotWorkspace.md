# RTPivotWorkspace<T>

![نمای مفهومی](../images/RTPivotWorkspace.svg)

این Workspace طراح چندبعدی Pivot، خود PivotGrid و Grid جزئیات را یکجا قرار می‌دهد. با دوبار کلیک روی یک Cell، رکوردهای اصلی پشت همان Row/Column در پنل پایین نمایش داده می‌شوند. Drill-down برای Pivot چندبعدی نیز به رکوردهای اصلی نوع `T` متصل است.

```csharp
workspace.Bind(orders, pivotFields, detailSelectors, detailColumns);

workspace.SetFilters(new[] {
    new RTFilter("region", RTFilterOperator.Equals, "North")
});

string layout = workspace.CaptureLayout();
workspace.RestoreLayout(layout);
```

`Filters` و `FilteredRowCount` از Designer داخلی در دسترس هستند و Filterها همراه Layout JSON ذخیره می‌شوند.

خود `Pivot` و `DrillDownGrid` از `RTGridControl` هستند؛ بنابراین می‌توان مستقیم با `RTGridExportService` خروجی CSV/XLSX/PDF/JSON/HTML گرفت:

```csharp
RTGridExportService.SaveXlsx("pivot.xlsx", workspace.Pivot);
RTGridExportService.SavePdf("pivot.pdf", workspace.Pivot);
```
