# RTGroupPanel

![Concept preview](../images/RTGroupPanel.svg)

Rounded owner-drawn group container with theme border, title cutout, DPI-aware radius and RTL title placement.

It can also behave as a collapsible settings section. Enable `Collapsible`, then use `Collapsed`, `Collapse()`, `Expand()` or `ToggleCollapsed()`. Child visibility is remembered while collapsed and restored on expansion.

```csharp
var group = new RTGroupPanel {
    Text = "Advanced settings",
    Collapsible = true,
    Dock = DockStyle.Top
};
group.CollapsedChanged += (_, _) => SaveUiState(group.Collapsed);
```

Automatic height collapse is applied for None/Top/Bottom docking. Fill/Left/Right layouts keep their parent-managed dimensions while child content is hidden.
