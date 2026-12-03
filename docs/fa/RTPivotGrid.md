# RTPivotGrid

![نمای مفهومی](../images/RTPivotGrid.svg)

PivotGrid اکنون Pivot چندبعدی، چند Measure، Calculated Value، Grand Total، Filter نوع‌دار، Layout JSON و Drill-down واقعی روی رکوردهای اصلی دارد.

با DoubleClick روی سلول مقدار، رویداد `DrillDownRequested` RowKey/ColumnKey و رکوردهای اصلی همان سلول را برمی‌گرداند. Totalها نیز مجموعه رکورد متناظر را برمی‌گردانند.

```csharp
pivotDesigner.SetFilters(new[] {
    new RTFilter("region", RTFilterOperator.Equals, "North")
});

var json = pivotDesigner.CaptureLayout();
pivotDesigner.RestoreLayout(json);
```

دکمه Filters داخل Pivot Designer ویرایشگر شرط‌های نوع‌دار را باز می‌کند. تعداد رکوردهای بعد از فیلتر از `FilteredRowCount` قابل دریافت است.

چون `RTPivotGrid` از `RTGridControl` ارث می‌برد، خروجی مستقیم با facade مشترک انجام می‌شود:

```csharp
RTGridExportService.SaveXlsx("pivot.xlsx", pivot);
RTGridExportService.SaveCsv("pivot.csv", pivot);
```

ماژول Pivot به Export وابستگی مستقیم ندارد.
