# RTGridExportService

Convenience export facade for a live `RTGridControl`. It captures only visible columns in current display order, then delegates to CSV, XLSX or independent PDF exporters. Stream and file-path overloads are provided.

```csharp
RTGridExportService.SaveXlsx("orders.xlsx", grid);
RTGridExportService.SavePdf("orders.pdf", grid,
    new RTPdfExportOptions("Orders", RightToLeft: true));
```
