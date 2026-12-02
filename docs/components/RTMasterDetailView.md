# RTMasterDetailView
A split master/detail view sharing the virtual grid engine. Bind the master source, master columns, a detail source factory indexed by the current master view row, and detail columns. Selection changes refresh the detail pane. The factory must return quickly and use stable row mappings. Inline nested detail rows and asynchronous remote loading are not implemented.

```csharp
var view = new RTMasterDetailView();
view.Bind(masterSource, masterColumns, row => GetDetails(row), detailColumns);
```