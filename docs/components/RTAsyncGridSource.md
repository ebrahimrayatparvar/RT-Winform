# RTAsyncGridSource
Async paged source with cancellation on query changes, page caching and LRU eviction. Construct on the UI thread with a synchronization context; implement IRTPageProvider with stable ordering and server-side filtering. Subscribe Changed to grid.RefreshRows and LoadFailed to error handling. Dispose when the view closes. Unloaded values are null until their page arrives.

![Concept illustration](../images/RTAsyncGridSource.svg)
