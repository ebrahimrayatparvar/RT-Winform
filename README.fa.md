# RT WinForms
کتابخانه مستقل کنترل‌های ویندوز فرم برای دات‌نت ۸ و ۱۰. پروژه در مرحله توسعه اولیه است.

کنترل‌های اولیه شامل دکمه، ویرایش تاریخ، ورودی متن، کمبوباکس، ورودی عددی، سوییچ و پنل هستند. ظاهر کامل طرح مرجع هنوز پیاده‌سازی نشده است.

تقویم پیش‌فرض میلادی است؛ تغییر تقویم نمایشی به شمسی نباید مقدار DateTime را تغییر دهد. کنترل‌های آینده نیز از همین قرارداد استفاده خواهند کرد.

برای اجرا در ویندوز:
```powershell
dotnet run --project src/RT.WinForms.Demo -f net10.0-windows
```

[مستندات انگلیسی کنترل‌ها](README.md) | [معماری و نقشه راه](docs/architecture.md)

## کنترل‌های جدید
RTCheckBox، RTRadioButton، RTLabel، RTMemoEdit، RTMaskedEdit، RTGroupPanel، RTSplitContainer، RTTabControl، RTFlowLayoutPanel، RTTableLayoutPanel، RTTrackBar، RTListBox، RTPictureBox، RTProgressBar، RTColorDialog، RTFontDialog، RTMessageBox
نسخه اولیه این کنترل‌ها از رفتار بومی ویندوز استفاده می‌کند و ظاهر اختصاصی کامل هنوز در دست توسعه است.

## گرید
نسخه اولیه RTGridControl با Virtual Mode، منبع داده قابل تعویض، نمایش تاریخ شمسی و میلادی، جابه‌جایی، مخفی‌سازی و ثابت کردن ستون‌ها و API فیلتر، مرتب‌سازی و خلاصه آماری اضافه شده است. رابط گرافیکی فیلتر و گروه‌بندی و مستر دیتیل هنوز آماده نیست.

## داده‌های درختی، Pivot و خروجی
نسخه اولیه TreeList با باز و بسته کردن گره‌ها، PivotGrid با محاسبات تجمیعی و خروجی CSV و XLSX بدون وابستگی جانبی اضافه شده است. خروجی PDF و امکانات پیشرفته تصویری هنوز آماده نیستند.
