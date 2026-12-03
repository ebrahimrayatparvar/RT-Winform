# RTAsyncLookupEdit

![Concept illustration](../images/RTAsyncLookupEdit.svg)

Remote lookup editor for large SQL/API datasets. The provider receives query text, an optional continuation token and a cancellation token. Search is debounced; opening a new request cancels the previous one and a generation check ignores stale responses.

```csharp
lookup.SetProvider(async (query, continuation, ct) => {
    var page = await service.SearchCustomersAsync(query, continuation, 50, ct);
    return new RTAsyncLookupPage(
        page.Items.Select(x => new RTLookupItem(x.Id, x.Name)).ToArray(),
        page.HasMore,
        page.NextToken);
});
```

The control does not assume offset paging; continuation tokens work with keyset/cursor paging. The application owns caching, authorization and server-side ranking.
