# RTDockWorkspace

![Concept illustration](../images/RTDockWorkspace.svg)

Registers application panes by stable key and manages Dock, Float, Hide and Show state. Layout capture stores each pane region, visibility, floating state and constrained floating bounds as JSON.

```csharp
workspace.RegisterPane("solution", "Solution", DockStyle.Left, () => new SolutionView());
workspace.RegisterPane("properties", "Properties", DockStyle.Right, () => new PropertiesView());

workspace.ShowPane("solution");
workspace.FloatPane("properties");
workspace.SaveLayout("workspace.json");
```

Pane factories are lazy: controls are created only when first shown.
