# RTMasterDetailView

Split master/detail view sharing the virtual grid engine. In addition to synchronous `Bind`, `BindAsync` accepts a cancellable asynchronous detail source factory. Changing the master row cancels the previous detail request and displays a loading indicator. `DetailLoadFailed` reports remote errors.
