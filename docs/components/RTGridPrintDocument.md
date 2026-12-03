# RTGridPrintDocument
Paginated table printing with repeated headers and calendar-aware date display. Supply a stable IRTGridSource and columns; dispose the document. ShowPreview opens the native print preview. PrintToPdf requires the Windows Microsoft Print to PDF driver and its unattended output support; it is not a standalone PDF encoder. Wide tables use equal-width columns, and long text is truncated. Verify fonts, RTL and printer output on Windows.
```csharp
using var document = new RTGridPrintDocument(source, columns);
document.ShowPreview(this);
```