# RTTreeList
Virtual grid-based hierarchy with parent keys, typed data columns, iterative expansion and cycle validation. Double-click a visible node to toggle expansion. Use a string-valued tree column.

```csharp
var tree = new RTTreeList();
tree.SetNodes(new[] { new RTTreeNode("root", null, new Dictionary<string,object?> { ["Name"]="Root" }), new RTTreeNode("child","root",new Dictionary<string,object?> { ["Name"]="Child" }) }, new[] { new RTGridColumn("Name","Name",typeof(string)) }, "Name");
tree.ExpandAll();
```
Node icons, lazy remote loading, custom indentation rendering, node editing, filtering and drag/drop are pending.