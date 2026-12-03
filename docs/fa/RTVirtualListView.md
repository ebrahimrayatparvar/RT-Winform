# Virtual List و Pager

![نمای مفهومی](../images/RTVirtualListView.svg)

`RTVirtualListView` از VirtualMode واقعی ListView استفاده می‌کند و برای هر ردیف `ListViewItem` نمی‌سازد. Source مسئول Cache و دریافت داده است، بنابراین برای لیست‌های بسیار بزرگ مناسب است.

`RTDataPager` مستقل از Grid و List طراحی شده و PageIndex، PageSize، TotalCount، Offset و رویداد PageChanged دارد.
