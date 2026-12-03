# RTAsyncGridCommitCoordinator

![Concept illustration](../images/RTAsyncGridCommit.svg)

Adds asynchronous persistence and optimistic-concurrency status to a transactional editable grid without coupling RT WinForms to a database.

Each edited cell moves through Pending → Saving → Saved, Error or Conflict. A generation counter ignores stale responses when the same cell is edited again before an earlier save finishes. Parallel commits are bounded.

```csharp
var transactional = new RTTransactionalGridSource(editable);
var coordinator = new RTAsyncGridCommitCoordinator(
    transactional,
    async (edit, ct) => {
        var result = await repository.UpdateCellAsync(
            edit.Row, edit.Column, edit.NewValue, ct);

        return result.Conflict
            ? RTGridCommitResult.ConcurrencyConflict(result.Error, result.ServerValues)
            : result.Success
                ? RTGridCommitResult.Ok()
                : RTGridCommitResult.Failed(result.Error);
    });

grid.BindEditable(transactional, columns);
grid.AttachCommitCoordinator(coordinator);
```

Set `AutoCommit=false` and call `CommitPendingAsync` for explicit Save workflows. The callback owns transaction boundaries, authentication and server concurrency tokens.
