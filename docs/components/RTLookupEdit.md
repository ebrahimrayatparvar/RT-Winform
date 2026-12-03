# RTLookupEdit

![Concept preview](../images/RTLookupEdit.svg)

Searchable typed lookup supporting both local item lists and asynchronous remote providers. Implement `IRTLookupProvider` for paged search and key resolution. Search input is debounced, stale requests are cancelled, `More` loads the next page, and `LoadFailed` surfaces provider errors.

```csharp
lookup.SetProvider(provider);
lookup.PageSize = 100;
lookup.Value = customerId;
```
