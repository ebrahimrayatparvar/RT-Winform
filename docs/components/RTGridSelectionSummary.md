# RTGridSelectionSummary

![Concept illustration](../images/RTGridSelectionSummary.svg)

Attach to a DataGridView/RTGridControl to calculate Count, Sum, Average, Minimum and Maximum for the currently selected numeric cells. `MaxSelectedCells` bounds work for very large selections.

```csharp
var summary = new RTGridSelectionSummary { Dock = DockStyle.Bottom };
summary.Attach(grid);
```
