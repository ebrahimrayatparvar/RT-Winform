# RTTransactionalGridSource

![Concept illustration](../images/RTTransactionalGrid.svg)

Wraps any `IRTEditableGridSource` with change tracking, bounded undo/redo history, pending change inspection, AcceptChanges and RejectChanges. `RTEditableGridControl` automatically handles Ctrl+Z and Ctrl+Y when bound to this wrapper.

```csharp
var editable = new RTEditableGridSource<Order>(rows, getters, setters);
var transaction = new RTTransactionalGridSource(editable);
grid.BindEditable(transaction, columns);

// after application persistence succeeds:
transaction.AcceptChanges();

// or rollback local edits:
transaction.RejectChanges(out var error);
```

Database transactions and optimistic concurrency remain owned by the application/repository layer; this class tracks UI-side edits without coupling the grid to a database.
