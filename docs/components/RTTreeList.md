# RTTreeList

![Concept preview](../images/RTTreeList.svg)

Hierarchical virtual grid with synchronous or asynchronous lazy loading, cancellation, ancestor-preserving filters, custom indentation, optional tri-state checks, per-node icons, inline tree-column editing, keyboard navigation, movement, summaries, drag/drop and persistent layout.

```csharp
var tree = new RTTreeList {
    Dock = DockStyle.Fill,
    ShowCheckBoxes = true,
    AllowNodeEditing = true,
    IndentWidth = 22
};

tree.SetLazyNodesAsync(
    roots, columns, "Name",
    node => node.Values["HasChildren"] is true,
    async (node, ct) => await repository.LoadChildren(node.Key, ct));

tree.NodeEdited += (_, e) => SaveNode(e.Node);
tree.NodeLoadFailed += (_, e) => Log(e.Exception);
```

`ExpandAsync` and `ExpandAllAsync` honor cancellation. `ExpandAllAsync` also has a node safety limit. Lazy-loaded keys must be new and unique.

Tri-state checks cascade to descendants and recompute ancestors. Space toggles the selected node when `ShowCheckBoxes=true`.

`MoveNode` rejects cycles. `RTTreeDragDropBehavior` provides visual parent reassignment on top of that API.

## Layout

`CaptureLayout` / `RestoreLayout` persist the underlying grid column layout plus expanded keys, check states, selected key, string filter, indentation and checkbox visibility.

```csharp
File.WriteAllText("tree-layout.json", tree.CaptureLayout());
tree.RestoreLayout(File.ReadAllText("tree-layout.json"));
```

Node images passed through `SetNodeIcon` remain caller-owned; the tree does not dispose them.
