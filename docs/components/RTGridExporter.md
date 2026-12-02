# RTGridExporter
Stream CSV or a minimal XLSX workbook from a typed IRTGridSource and explicit columns. XLSX uses inline strings rather than formulas; numeric and boolean values are typed. Dates are Gregorian ISO text, not Excel date serials yet. CSV protects spreadsheet formula-like text with an apostrophe (including negative numeric strings); use XLSX for typed numeric data. Output streams remain open. No external runtime dependencies.

```csharp
using var stream = File.Create("orders.xlsx");
RTGridExporter.WriteXlsx(stream, source, columns);
```
PDF, print preview, formatting, multi-sheet export, Excel date formatting, and cross-application compatibility tests are pending.