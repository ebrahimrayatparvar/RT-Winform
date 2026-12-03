# RTServerGridControl

![نمای مفهومی](../images/RTServerGridControl.svg)

نسخه سطح بالاتر Server Mode که `RTAsyncGridSource` را مدیریت می‌کند، با رسیدن Page جدید Grid را Refresh می‌کند، وضعیت Loading دارد و خطاهای Provider را از طریق رویداد `QueryFailed` اعلام می‌کند.

```csharp
await grid.BindProviderAsync(provider, columns, pageSize: 200, maxPages: 20);
```

Provider می‌تواند Query را با SQL Server، Dapper، EF Core یا API اجرا کند. Sort پایدار برای Paging الزامی است.
