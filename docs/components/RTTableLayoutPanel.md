# RTTableLayoutPanel

![Concept preview](../images/RTTableLayoutPanel.svg)

Double-buffered table layout that follows RT theme colors and density. `AlternateSurface` selects the secondary surface and `UseThemePadding` applies spacing from the active theme metrics.

```csharp
var layout = new RTTableLayoutPanel {
    ColumnCount = 2,
    AlternateSurface = true,
    UseThemePadding = true
};
```

All native row/column sizing modes and layout behavior remain available.
