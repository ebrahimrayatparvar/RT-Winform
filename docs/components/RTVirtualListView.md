# RTVirtualListView and RTDataPager

![Concept illustration](../images/RTVirtualListView.svg)

`RTVirtualListView` uses native ListView VirtualMode and retrieves only visible items from `IRTVirtualListSource`. The source owns caching and remote-data policy, so the control does not materialize one million `ListViewItem` objects.

`RTDataPager` is independent from Grid/List and exposes PageIndex, PageSize, TotalCount, Offset and PageChanged.

```csharp
var source = new RTDelegateVirtualListSource(
    count: 1_000_000,
    text: (row, column) => repository.GetCachedText(row, column));

list.SetSource(source, new[] {
    new RTVirtualListColumn("Name", "Name", 260),
    new RTVirtualListColumn("Status", "Status", 120)
});

pager.SetState(source.Count);
pager.PageChanged += async (_, e) =>
    await repository.LoadPageAsync(e.PageIndex, e.PageSize);
```
