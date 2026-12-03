# RTTreeList

![Concept preview](../images/RTTreeList.svg)

Hierarchical virtual grid with lazy child loading, tri-state checks, filtering with ancestors, keyboard navigation, node movement, descendant summaries and drag/drop behavior. `NodeImageSelector`, `NodeImageSize` and `IndentWidth` add per-node images and controllable hierarchy indentation; RTL mirrors indentation automatically.

```csharp
tree.NodeImageSelector = node => icons[node.Values["Type"]?.ToString() ?? "default"];
tree.IndentWidth = 22;
tree.ShowCheckBoxes = true;
```
