# RTGridExportService

Facade خروجی مستقیم از `RTGridControl` است. فقط ستون‌های Visible با ترتیب فعلی `DisplayIndex` دریافت می‌شوند و CSV، XLSX، JSON، HTML، PDF تصویری یا PDF متنی قابل جستجو تولید می‌شود.

```csharp
RTGridExportService.SaveSearchablePdf(
    "orders-searchable.pdf",
    grid,
    new RTSearchablePdfExportOptions(
        Title: "سفارش‌ها",
        FontFilePath: @"C:\Windows\Fonts\segoeui.ttf",
        RightToLeft: true));
```

PDF متنی به فونت TrueType قابل Embed نیاز دارد که برنامه میزبان معرفی می‌کند. برای بیشترین Fidelity فارسی/عربی می‌توان از مسیر Raster PDF استفاده کرد.
