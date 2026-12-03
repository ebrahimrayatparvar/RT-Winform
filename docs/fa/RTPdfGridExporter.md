# خروجی PDF مستقل

![نمای مفهومی](../images/RTPdfGridExporter.svg)

`RTPdfGridExporter` بدون نیاز به درایور Microsoft Print to PDF گزارش Grid را به PDF تبدیل می‌کند. صفحه ابتدا با GDI+ رندر می‌شود و سپس به‌صورت تصویر داخل PDF قرار می‌گیرد؛ بنابراین نمایش فارسی و راست‌به‌چپ بر اساس فونت نصب‌شده ویندوز حفظ می‌شود.

مزیت اصلی این روش نداشتن وابستگی خارجی است. متن داخل PDF به‌صورت تصویر است و قابل انتخاب نیست.


نمونه تنظیمات مستقل Raster:

```csharp
RTPdfGridExporter.WritePdf("report.pdf", source, columns,
    new RTRasterPdfExportOptions(
        Title: "گزارش",
        RightToLeft: true,
        Dpi: 144));
```
