# RTGridExporter

CSV and dependency-free XLSX export for an `IRTGridSource`. XLSX now writes `DateTime` and `DateOnly` as native Excel serial dates with a date number format when `RTExportDateMode.TypedGregorian` is selected (the default). `DisplayCalendarText` explicitly exports formatted Persian/Gregorian display text instead, while `IsoText` writes ISO strings.

```csharp
RTGridExporter.WriteXlsx(stream, source, columns,
    new RTExportOptions(RTExportDateMode.TypedGregorian));
RTGridExporter.WriteCsv(stream, source, columns,
    new RTExportOptions(RTExportDateMode.DisplayCalendarText));
```

CSV formula-like strings are prefixed to reduce spreadsheet formula injection risk.
