# RTPdfExporter

![نمای مفهومی](../images/RTPdfExporter.svg)

خروجی PDF مستقل از درایور ویندوز اضافه شده است. هر صفحه ابتدا با GDI+ رندر و سپس به‌صورت JPEG داخل PDF قرار می‌گیرد؛ بنابراین متن فارسی، RTL و تاریخ شمسی نیز بدون نیاز به فونت داخلی PDF قابل نمایش هستند.

```csharp
using var file = File.Create("orders.pdf");
RTPdfExporter.WritePdf(file, source, columns,
    new RTPdfExportOptions("گزارش سفارش‌ها", RightToLeft: true));
```

این روش PDF تصویری تولید می‌کند؛ متن داخل آن قابل انتخاب و جستجو نیست. برای PDF متنی، موتور Embed فونت باید در آینده اضافه شود.
