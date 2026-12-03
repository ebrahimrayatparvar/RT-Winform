# Structured grid export

![Concept illustration](../images/RTStructuredExporter.svg)

RT WinForms grid export now covers CSV, XLSX, independent PDF, JSON and self-contained HTML. `RTGridExportService` exports the current visible grid columns in display order. JSON can include a column schema; HTML supports RTL, row numbers and display-calendar dates.

`RTExportDialog` provides one themed dialog for choosing format and date representation.

```csharp
RTExportDialog.Show(this, grid, "orders");

// direct API
using var stream = File.Create("orders.json");
RTGridExportService.WriteJson(stream, grid,
    new RTJsonExportOptions(Indented: true, IncludeSchema: true));
```
