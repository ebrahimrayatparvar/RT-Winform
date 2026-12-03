# RTGridSearchPanel

پنل جست‌وجوی کامل برای `RTGridControl` است و روی ردیف‌های Virtual Source نیز کار می‌کند.

## امکانات

- رفتن به نتیجه قبلی و بعدی
- اسکرول خودکار Grid به سلول پیدا شده
- جست‌وجو در تمام ستون‌های قابل مشاهده
- امکان محدود کردن جست‌وجو به ستون فعال با `SearchAllColumns = false`
- جست‌وجوی حساس به حروف با `MatchCase`
- جست‌وجوی کلمه کامل با `WholeWord`
- Wrap شدن نتایج با `WrapSearch`
- کلید `Enter` برای نتیجه بعدی
- `Shift+Enter` برای نتیجه قبلی
- `Escape` برای پاک کردن جست‌وجو
- نمایش شماره نتیجه فعلی و تعداد کل نتایج
- Localization برای متن دکمه‌ها و Placeholder
- متدهای `FindNext()`، `FindPrevious()` و `ClearSearch()`

## نمونه

```csharp
var search = new RTGridSearchPanel
{
    Dock = DockStyle.Top,
    SearchAllColumns = true,
    MatchCase = false,
    WholeWord = false,
    WrapSearch = true
};

search.Attach(grid);
search.Query = "تهران";
```
