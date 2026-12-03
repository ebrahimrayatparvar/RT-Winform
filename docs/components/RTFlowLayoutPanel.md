# RTFlowLayoutPanel

![Concept preview](../images/RTFlowLayoutPanel.svg)

Double-buffered FlowLayoutPanel that follows the RT theme. `AlternateSurface` switches to the semantic secondary surface and `UseThemePadding` uses spacing from the active density profile.

```csharp
var commands = new RTFlowLayoutPanel {
    AutoScroll = true,
    AlternateSurface = true,
    UseThemePadding = true,
    WrapContents = false
};
```

Native flow layout, anchoring, docking and AutoScroll behavior are retained.
