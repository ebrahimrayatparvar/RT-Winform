# RTGridLookupEdit

Lookup چندستونی با Popup و Search برای داده Local/In-Memory است. برای Paging و منبع Remote همچنان `RTAsyncLookupEdit` گزینه مناسب است.

```csharp
lookup.SetItems(items, columns, searchableColumns: new[] { "Code", "Name" });
lookup.DisplayColumn = "Name";
lookup.Value = customerId;
```

`Value` Key واقعی آیتم را نگه می‌دارد. DateTime/DateOnly در مدل نوع‌دار باقی می‌مانند و فقط هنگام نمایش بر اساس تقویم سراسری میلادی/شمسی Format می‌شوند.
