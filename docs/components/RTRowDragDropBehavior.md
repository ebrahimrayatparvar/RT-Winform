# RTRowDragDropBehavior

Attach row drag-and-drop reordering to `RTGridControl` backed by an `IRTReorderableGridSource`. `RTReorderableGridSource<T>` wraps an `IList<T>` and mutates its order when a row is dropped.

```csharp
var source = new RTReorderableGridSource<Item>(items, selectors);
grid.SetSource(source, columns);
using var reorder = new RTRowDragDropBehavior(grid, source);
```

Do not attach it to sorted/grouped views where visual order differs from storage order.
