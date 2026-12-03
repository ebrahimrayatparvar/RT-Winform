# RTBandedGridControl

![Concept illustration](../images/RTBandedGridControl.svg)

Two-level grid headers group related columns under a shared band caption while retaining RTGridControl virtual-mode behavior, column visibility and ordering.

```csharp
grid.SetSource(source, columns);
grid.SetBands(new[] {
    new RTGridBand("Customer", new[] { "Name", "Region" }),
    new RTGridBand("Order", new[] { "Date", "Total" })
});
```
