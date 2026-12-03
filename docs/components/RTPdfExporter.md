# PDF exporters

![Concept preview](../images/RTPdfExporter.svg)

RT WinForms provides two dependency-free PDF paths for grid data.

## High-fidelity raster PDF

`RTPdfExporter` and `RTPdfGridExporter` render each page with GDI+ and embed the result as an image. This is the safest option for Persian/Arabic shaping, arbitrary installed Windows fonts and exact visual fidelity, but the page text is not selectable/searchable.

```csharp
using var file = File.Create("orders.pdf");
RTPdfExporter.WritePdf(file, source, columns,
    new RTPdfExportOptions("Orders", RightToLeft: true));
```

## Searchable Unicode PDF

`RTSearchablePdfExporter` embeds a caller-supplied TrueType `.ttf` as a Type0/CIDFont, writes vector text, a CID-to-glyph map and a ToUnicode map, and adds `ActualText` so logical cell content remains searchable/selectable.

No font file is bundled with RT WinForms. Supply a font that your application is licensed to embed. The exporter reads `OS/2.fsType` and rejects Restricted License Embedding and bitmap-only fonts for searchable text output.

```csharp
RTGridExportService.SaveSearchablePdf(
    "orders-searchable.pdf",
    grid,
    new RTSearchablePdfExportOptions(
        Title: "Orders",
        FontFilePath: @"C:\Windows\Fonts\segoeui.ttf",
        RightToLeft: true));
```

The built-in Arabic/Persian shaper covers common Arabic and Persian joining forms, including Persian letters such as پ، چ، ژ، ک، گ and ی. Fonts that expose only advanced OpenType GSUB shaping and do not contain usable presentation-form glyphs may not match GDI+ exactly; use the raster exporter when visual fidelity is more important than searchable text.

The searchable backend currently accepts standalone TrueType fonts with Unicode cmap format 4 or 12. TTC collections and CFF-only OpenType fonts are intentionally rejected rather than silently producing a broken PDF.
