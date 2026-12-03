# RTPdfGridExporter

![Concept illustration](../images/RTPdfGridExporter.svg)

Standalone PDF export without relying on Microsoft Print to PDF. Each page is rendered with GDI+ to a JPEG and embedded into a PDF page, which preserves Persian/Arabic shaping according to the installed Windows font.

```csharp
RTPdfGridExporter.WritePdf("report.pdf", source, columns,
    new RTRasterPdfExportOptions(Title: "Sales report", RightToLeft: true));
```

This design favors predictable Windows rendering and zero external PDF dependencies. Output is rasterized, so text is not selectable and large reports can be larger than vector PDFs.
