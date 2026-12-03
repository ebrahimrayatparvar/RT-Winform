# RTMemoryGridSource<T>

In-memory typed grid source with stable sorting/filtering, summaries and optional stable row keys. Pass a unique `keySelector` to preserve identity across query changes, then use `GetRowKey`, `IndexOfKey` or `TryGetRowByKey`.
