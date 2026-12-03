# RTPdfExporter

![Concept preview](../images/RTPdfExporter.svg)

Dependency-free PDF generation for grid sources. Each page is rendered with GDI+ to a JPEG and embedded into a standards-compatible PDF container. This makes Persian/Arabic text, RTL layout, active calendar formatting and arbitrary installed-font glyphs render consistently without embedding a PDF font.

```csharp
using var file = File.Create("orders.pdf");
RTPdfExporter.WritePdf(file, source, columns,
    new RTPdfExportOptions("Orders", RightToLeft: true));
```

This exporter intentionally produces image-based pages: text is not selectable/searchable inside the PDF. For searchable vector text, a future font-embedding backend is required.
