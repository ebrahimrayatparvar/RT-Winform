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

## برنامه نمایشی
گالری تب‌بندی شده شامل کنترل‌های استاندارد، انتخاب اسکین و تقویم، RTL، گرید با ۱۰۰ هزار رکورد آزمایشی، فیلتر و خروجی اکسل، درخت و Pivot است. اجرای ویندوز و اندازه‌گیری عملکرد هنوز تأیید نشده است.

## ویرایشگرهای تکمیلی
تقویم گرافیکی ماهانه شمسی و میلادی، DatePicker، انتخابگر رنگ و فونت اضافه شدند. پنجره‌های رنگ و فونت فعلاً از دیالوگ بومی ویندوز استفاده می‌کنند.

## امکانات پیشرفته گرید
فیلتر نوع‌دار چندستونی، مرتب‌سازی چندستونی، پنجره فیلتر ستون، ذخیره و بازیابی چیدمان و منبع داده گروه‌بندی باز و بسته‌شونده اضافه شده‌اند. اتصال همه این ابزارها به گالری و مستر دیتیل کامل هنوز باقی مانده است.

## رابط پیشرفته گرید
RTGridView با فیلتر ستون، مرتب‌سازی چندستونی، گروه‌بندی، رنگ‌بندی شرطی و خلاصه آماری و RTMasterDetailView با نمایش جزئیات در پنل جدا اضافه شدند. تست ویندوز و جزئیات توکار هنوز باقی است.

## رندر و دکمه‌ها
موتور رسم مشترک، گرادیان، سایه تقریبی، انیمیشن زمان‌محور، کارت، دکمه منودار و دکمه دو قسمتی اضافه شدند. دکمه اصلی از Badge و حالت Loading متنی پشتیبانی می‌کند.

## نمودار، ناوبری و چاپ
نمودارهای اولیه، ریبون تب‌بندی شده، منوی کناری و مسیر ناوبری، چاپ چندصفحه‌ای و پیش‌نمایش چاپ اضافه شدند. خروجی PDF به درایور Microsoft Print to PDF وابسته است و هنوز موتور مستقل PDF نیست.

## آیکن و بسته‌بندی
رندر آیکن SVG تک‌رنگ با مجموعه محدود دستورات مسیر و شکل‌ها و کنترل RTSvgPictureBox اضافه شد. اسکریپت ساخت بسته‌های محلی NuGet نیز اضافه شده است؛ هنوز بسته‌ای منتشر نشده و مجوز انتشار باید تعیین شود.

## ویرایش گرید و تست عملکرد
گرید قابل ویرایش با منبع داده نوع‌دار، ویرایشگر زمان و رمز عبور و ابزار اندازه‌گیری فیلتر، مرتب‌سازی و خروجی اضافه شدند. نتایج Benchmark هنوز اجرا و تأیید نشده‌اند.

## گروه‌بندی چندسطحی و جزئیات توکار
منبع داده گروه‌بندی چندسطحی و نمایش ردیف‌های جزئیات داخل همان گرید اضافه شدند. این منابع با API گرید مجازی قابل استفاده‌اند و هنوز تست اجرایی ویندوز ندارند.

## ویرایشگرهای تکمیلی
ورودی متن با کادر گرد، Lookup جستجوپذیر و انتخاب بازه تاریخ شمسی و میلادی اضافه شدند.

## کنترل‌های جدید با مستندات تصویری دوزبانه
- [RTBadge](docs/fa/RTBadge.md): نشان وضعیت با پس‌زمینه قابل تنظیم.
- [RTSeparator](docs/fa/RTSeparator.md): جداکننده افقی یا عمودی هماهنگ با تم.
- [RTLoadingIndicator](docs/fa/RTLoadingIndicator.md): نشانگر بارگذاری متحرک با ویژگی Running.
- [RTButtonGroup](docs/fa/RTButtonGroup.md): گروه دکمه انتخابی با رویداد تغییر انتخاب.
- [RTCheckedComboBox](docs/fa/RTCheckedComboBox.md): انتخاب چندگانه با کلیدهای نوع‌دار و کنترل‌های هم‌خانواده.
- [RTTokenEdit](docs/fa/RTTokenEdit.md): ورود برچسب متنی با Enter و حذف با کلیک.
- [RTHyperLinkEdit](docs/fa/RTHyperLinkEdit.md): رویداد فعال‌سازی لینک؛ مسیریابی با برنامه میزبان.
- [RTImageEdit](docs/fa/RTImageEdit.md): انتخاب و پیش‌نمایش تصویر؛ مالکیت کپی خروجی با فراخواننده.
- [RTCalculatorEdit](docs/fa/RTCalculatorEdit.md): ویرایشگر اعشاری با ماشین‌حساب چهار عمل اصلی.

## چیدمان و ناوبری
- [RTAccordion](docs/fa/RTAccordion.md): بخش‌های باز و بسته‌شونده با حالت انتخاب تکی.
- [RTLayoutControl](docs/fa/RTLayoutControl.md): چیدمان دو ستونه عنوان و ویرایشگر.
- [RTScrollPanel](docs/fa/RTScrollPanel.md): پنل دارای اسکرول هماهنگ با تم.
- [RTDockPanel](docs/fa/RTDockPanel.md): پنج ناحیه ثابت Dock؛ بدون پنجره شناور یا جابه‌جایی کشیدنی.
- [RTWizardControl](docs/fa/RTWizardControl.md): ویزارد چندمرحله‌ای با اعتبارسنجی و رویداد پایان.
- [RTApplicationShell](docs/fa/RTApplicationShell.md): فرم، منو، نوار ابزار، نوار وضعیت، صفحه آغازین و اعلان زمان‌دار هماهنگ با تم.
- [RTFileDialogs](docs/fa/RTFileDialogs.md): پنجره‌های باز و ذخیره فایل و دریافت متن.

## زیرساخت و گرید پیشرفته
- [RTSettings](docs/fa/RTSettings.md): تنظیمات سراسری تم، تقویم و فرهنگ و ذخیره JSON.
- [RTAsyncGridSource](docs/fa/RTAsyncGridSource.md): صفحه‌بندی غیرهمزمان، لغو درخواست قبلی و کش محدود.
- [RTFilterBuilder](docs/fa/RTFilterBuilder.md): ساخت فیلترهای ترکیبی چندسطحی.
- [RTRepositoryEditors](docs/fa/RTRepositoryEditors.md): کارخانه ایجاد ویرایشگرهای نوع‌دار سلول؛ اتصال خودکار هنوز باقی است.

## تکمیل TreeList و PivotGrid
- [RTTreeList](docs/fa/RTTreeList.md): فیلتر سلسله‌مراتبی، ExpandTo، انتخاب و ناوبری صفحه‌کلید.
- [RTPivotGrid](docs/fa/RTPivotGrid.md): چند Measure، Totals و Grand Total.

## Repository Editorهای گرید
[RTRepositoryEditors](docs/fa/RTRepositoryEditors.md) برای Text، Numeric، CheckBox، Lookup، Date، Image و Button تکمیل شد و به RTEditableGridControl متصل است.

## PDF مستقل
[RTPdfExporter](docs/fa/RTPdfExporter.md) خروجی PDF تصویری چندصفحه‌ای با پشتیبانی از RTL، فارسی و تقویم فعال را بدون Microsoft Print to PDF تولید می‌کند.

## Skin و Chart
- [RTTheme](docs/fa/RTTheme.md): پروفایل کامل تم، Density و Skinهای جدید.
- [RTChartControl](docs/fa/RTChartControl.md): نمودار چندسری، Legend، Doughnut و HorizontalBar.

## تکمیل RTGridView
[RTGridView](docs/fa/RTGridView.md) با جستجوی سریع، انتخاب مقادیر مشابه Excel و گروه‌بندی چندستونی تکمیل شد. [RTGridNavigator](docs/fa/RTGridNavigator.md) نیز برای حرکت ردیفی اضافه شد.

## Editorهای اختصاصی و Design-time
- [RTComboEdit](docs/fa/RTComboEdit.md): Combo اختصاصی جستجوپذیر.
- [RTNumericEdit](docs/fa/RTNumericEdit.md): ورودی عددی با Chrome اختصاصی.
- [Design-time](docs/fa/design-time.md): کاتالوگ کامپوننت و Presetهای Designer.

## گالری به‌روز شد
Demo اکنون کنترل‌های جدید، Pivot چند Measure، Chart چندسری، PDF مستقل، Grid چندگروهی و Component Catalog را نیز نمایش می‌دهد.

## Validation و Stable Row Key
- [RTValidationProvider](docs/fa/RTValidationProvider.md): اعتبارسنجی مدل و کنترل.
- [RTMemoryGridSource](docs/fa/RTMemoryGridSource.md): هویت پایدار ردیف در فیلتر و Sort.

## قرارداد تاریخ در Export
[RTGridExporter](docs/fa/RTGridExporter.md) تاریخ را در XLSX به‌صورت Typed Excel Date نگه می‌دارد و خروجی متن تقویم نمایشی فقط با Option صریح فعال می‌شود.

## Drag & Drop و Pin ستون
[RTRowDragDropBehavior](docs/fa/RTRowDragDropBehavior.md) جابه‌جایی واقعی ردیف‌های یک لیست قابل تغییر را اضافه می‌کند و منوی RTGridView نیز Pin/Unpin ستون دارد.

## Design Host و Accessibility
- [Design Host](docs/fa/design-host.md): پیش‌نمایش مستقل کامپوننت‌ها خارج از Process برنامه میزبان.
- [RTAccessibility](docs/fa/RTAccessibility.md): نام‌گذاری دسترس‌پذیر، Role، RTL و بررسی کنترل‌های بدون AccessibleName.

## مستندات تصویری یکپارچه
برای کنترل‌های پایه و ماژول‌های قدیمی نیز تصویر مفهومی در `docs/images` و صفحه فارسی در `docs/fa` اضافه شد. صفحات انگلیسی در مرحله بعد به همین تصاویر مشترک متصل می‌شوند.

## Column Options
RTGridColumn به تنظیمات کامل نمایش، فرمت، Alignment، Freeze، Visibility و ReadOnly مجهز شد.

## UI پیشرفته Tree و Pivot
- [RTTreeDragDropBehavior](docs/fa/RTTreeDragDropBehavior.md): تغییر Parent با Drag & Drop.
- [RTPivotDesigner](docs/fa/RTPivotDesigner.md): انتخاب Row/Column/Measure و Aggregate در رابط کاربری.

## Pivot چندبعدی
[RTPivotMatrix](docs/fa/RTPivotMatrix.md) برای Dimensionهای چندسطحی Row/Column و Measureهای محاسباتی اضافه شد.

## نمودار XY
[RTXYChartControl](docs/fa/RTXYChartControl.md) محور X عددی واقعی، Zoom، Hit Test، داده زنده و Decimation رندر را اضافه می‌کند.

## پوسته مدرن برنامه
- [RTModernForm](docs/fa/RTModernForm.md): فرم Borderless با TitleBar و Resize/Drag.
- [RTRoundedPictureBox](docs/fa/RTRoundedPictureBox.md): نمایش تصویر با Clip گرد.

## جستجو و Clipboard
Grid Search، کپی ردیف‌های انتخابی و Find/Replace متنی به مجموعه اضافه شدند.

## Export مستقیم Grid
RTGridExportService خروجی CSV/XLSX/PDF را مستقیماً از ستون‌های قابل‌مشاهده RTGridControl تولید می‌کند. Ctrl+C و Ctrl+Shift+C نیز کپی بدون/با Header هستند.
