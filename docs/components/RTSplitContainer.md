# RTSplitContainer

![Concept preview](../images/RTSplitContainer.svg)

Theme-aware SplitContainer with colored splitter, optional grip and interactive panel collapsing.

Set `CollapsiblePanel` to Panel1 or Panel2. `DoubleClickToCollapse` lets users double-click the splitter, while `CollapsePanel()`, `ExpandPanel()` and `ToggleCollapsed()` provide programmatic control. The previous splitter distance is restored on expansion.

```csharp
var split = new RTSplitContainer {
    Dock = DockStyle.Fill,
    CollapsiblePanel = RTCollapsibleSplitPanel.Panel1,
    DoubleClickToCollapse = true,
    ShowGrip = true
};
```
