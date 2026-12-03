# RTTreeListView

![Concept illustration](../images/RTTreeListView.svg)

Composite tree workspace with debounced multi-column search, ancestor-preserving filtering, Expand all / Collapse all, node count and selected-node path. Lazy trees can use `ExpandAllAsync` with cancellation and a node safety limit.

```csharp
view.SetLazyNodesAsync(
    roots, columns, "Name",
    node => node.Values["HasChildren"] is true,
    async (node, ct) => await repository.LoadChildren(node.Key, ct),
    searchableColumns: new[] { "Name", "Code" });
```

The underlying `RTTreeList` still exposes tri-state checks, icons, inline editing, node movement, drag/drop and summaries.
