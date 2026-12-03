# خروجی PDF

![نمای مفهومی](../images/RTPdfExporter.svg)

RT WinForms دو مسیر مستقل و بدون پکیج ثالث برای PDF دارد.

## PDF تصویری با بیشترین سازگاری

`RTPdfExporter` و `RTPdfGridExporter` صفحه را با GDI+ رندر و به‌صورت تصویر داخل PDF قرار می‌دهند. این مسیر برای شکل‌دهی فارسی/عربی و Fidelity ظاهری مطمئن‌تر است، ولی متن قابل انتخاب و جستجو نیست.

## PDF متنی و قابل جستجو

`RTSearchablePdfExporter` یک فونت TrueType که برنامه میزبان معرفی می‌کند Embed می‌کند و PDF متنی Type0/CIDFont می‌سازد. `ToUnicode` و `ActualText` نیز نوشته می‌شوند تا محتوای منطقی سلول‌ها قابل Search/Copy باشد.

هیچ فایل فونتی داخل RT WinForms قرار داده نمی‌شود؛ برنامه باید فونتی را معرفی کند که مجوز Embed کردن آن را دارد. Exporter مقدار `OS/2.fsType` را می‌خواند و فونت‌های Restricted License Embedding یا Bitmap-only را برای PDF متنی رد می‌کند.

```csharp
RTGridExportService.SaveSearchablePdf(
    "orders-searchable.pdf",
    grid,
    new RTSearchablePdfExportOptions(
        Title: "گزارش سفارش‌ها",
        FontFilePath: @"C:\Windows\Fonts\segoeui.ttf",
        RightToLeft: true));
```

Shaper داخلی فرم‌های اتصال رایج فارسی/عربی و حروف فارسی پ، چ، ژ، ک، گ و ی را پوشش می‌دهد. اگر یک فونت فقط به GSUB پیشرفته OpenType وابسته باشد و Presentation Glyph مناسب نداشته باشد، برای Fidelity کامل بهتر است از PDF تصویری استفاده شود.

Backend متنی فعلاً فونت TrueType مستقل با Unicode cmap نوع 4 یا 12 را می‌پذیرد. TTC و فونت CFF-only به‌صورت صریح رد می‌شوند تا PDF خراب تولید نشود.
