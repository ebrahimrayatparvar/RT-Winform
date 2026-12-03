# RTTreeList

![Concept preview](../images/RTTreeList.svg)

Hierarchical virtual grid with expand/collapse, keyboard navigation, ExpandTo, node selection, filtering that preserves matching ancestors, and access to visible nodes. The first string column is used as the tree column. Filtering automatically expands ancestor paths.

```csharp
tree.SetNodes(nodes, columns, "Name");
tree.SetFilter(n => Convert.ToString(n.Values["Name"])?.Contains("server", StringComparison.OrdinalIgnoreCase) == true);
tree.ExpandTo("node-42");
```

The illustration is a design reference, not a runtime screenshot.
