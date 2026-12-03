# RTGridReportDocument

![Concept illustration](../images/RTGridReportDocument.svg)

Paginated printable grid report with title, subtitle, optional logo, header/footer text, generated timestamp, page numbers, landscape mode and configurable margins. Column widths are proportionally fitted to the printable page while dates follow the active display calendar.

```csharp
using var report = new RTGridReportDocument(
    source,
    columns,
    new RTReportOptions(
        Title: "Sales Report",
        Subtitle: "North region",
        FooterText: "Confidential",
        Landscape: true,
        Logo: logo));

report.ShowPreview(this);
```

The report document uses the Windows printing pipeline. Use the independent PDF exporter when printer-independent PDF bytes are required.
