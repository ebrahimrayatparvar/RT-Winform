# RTServerGridControl

![Concept illustration](../images/RTServerGridControl.svg)

High-level server-mode grid that owns an `RTAsyncGridSource`, refreshes when pages arrive, exposes loading state, and forwards provider errors.

```csharp
await grid.BindProviderAsync(provider, columns, pageSize: 200, maxPages: 20);
await grid.ApplyQueryAsync(
    new[] { new RTSort("Date", Descending: true) },
    new[] { new RTFilter("Region", RTFilterOperator.Equals, "North") });
```

Construct and bind on the WinForms UI thread. `IRTPageProvider` remains responsible for translating filters/sorts to SQL, HTTP, Dapper, EF Core, or another backend and must use stable ordering.
