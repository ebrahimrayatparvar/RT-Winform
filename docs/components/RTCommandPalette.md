# RTCommandPalette

![Concept illustration](../images/RTCommandPalette.svg)

Searchable keyboard-friendly command palette with command categories, keywords, optional shortcuts and dynamic enabled predicates. `RTCommandRegistry` can also execute registered shortcuts.

```csharp
var commands = new[] {
    new RTCommand("orders.open", "Open orders", "Navigation", OpenOrders, Keys.Control | Keys.O),
    new RTCommand("report.export", "Export report", "Data", ExportReport)
};
RTCommandPalette.Show(this, commands);
```
