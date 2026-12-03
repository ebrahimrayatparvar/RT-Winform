# RTTimeSpanEdit

ویرایشگر نوع‌دار مدت‌زمان شامل روز، ساعت، دقیقه و ثانیه است. مقدار اصلی همیشه `TimeSpan` باقی می‌ماند و رشته نمایشی به‌عنوان داده ذخیره نمی‌شود.

```csharp
duration.AllowNegative = true;
duration.Value = TimeSpan.FromDays(2) + TimeSpan.FromHours(5);
```

علامت مثبت/منفی با دکمه قابل تغییر است و Minimum/Maximum نیز از نوع TimeSpan هستند.
