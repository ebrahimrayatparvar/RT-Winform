# RTGridExportService

Convenience export facade for a live `RTGridControl`. It captures only visible columns in current display order, then delegates to CSV, XLSX, JSON, HTML, raster PDF or searchable PDF exporters. Stream and file-path overloads are provided.

```csharp
RTGridExportService.SaveXlsx("orders.xlsx", grid);

RTGridExportService.SavePdf("orders-raster.pdf", grid,
    new RTPdfExportOptions("Orders", RightToLeft: true));

RTGridExportService.SaveSearchablePdf(
    "orders-searchable.pdf",
    grid,
    new RTSearchablePdfExportOptions(
        Title: "Orders",
        FontFilePath: @"C:\Windows\Fonts\segoeui.ttf",
        RightToLeft: true));
```

Searchable PDF requires a caller-supplied embeddable TrueType font. Use the raster PDF APIs when exact GDI+ Persian/Arabic shaping is more important than selectable/searchable text.
