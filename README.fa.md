# RT WinForms

![نمای معماری](docs/images/architecture.svg)

RT WinForms یک مجموعه ماژولار کامپوننت WinForms برای .NET 8 و .NET 10 است. سورس فعلی یک Preview فعال است؛ اجرای تست نهایی، Benchmark و انتشار عمومی NuGet طبق تصمیم پروژه در مرحله جدا انجام می‌شوند.

[README انگلیسی](README.md) | [معماری](docs/architecture.md) | [مستندات فارسی](docs/fa)

## قرارداد تاریخ

تقویم پیش‌فرض میلادی است. داده داخلی در Grid، Tree، Pivot، Query، ذخیره‌سازی و Export از نوع DateTime / DateOnly باقی می‌ماند. تغییر سراسری به تقویم شمسی فقط نمایش و Parse را تغییر می‌دهد.

## Skin و Rendering

ModernLight، ModernDark، Flat، Classic، Fluent، HighContrast، Ocean، Emerald و Rose همراه با Density، Accent سفارشی، Palette معنایی، Radius، Gradient، Shadow و Scheduler مشترک Animation پیاده‌سازی شده‌اند.

## Controls و Editors

Button با Shape/Gradient/Badge/Loading، Text/Memo/Masked گرد، Numeric/Combo، Date/Time/Password، Lookup محلی و Async، MultiSelect، Token، Image، Calculator، Calendar شمسی/میلادی، DateRange، Color/Font/Time Picker، Toggle سه‌حالته انیمیشنی، Validation، SVG، Card، Accordion، Layout، Wizard، Dock/Float، Panel، Split، Tab، TrackBar، Progress و PictureBox گرد موجود هستند.

## Grid

Virtual Mode، Stable Row Key، Filter نوع‌دار و AND/OR/NOT، انتخاب مقادیر مشابه Excel، Search، Sort و Group چندستونی، Summary، Conditional Formatting، Column Chooser/Pin/Layout، Repository Editor، Editable Grid، Master/Detail دوپنله و Inline و Async، Async Paging، Drag & Drop، Clipboard، Navigator و Export مستقیم پیاده‌سازی شده‌اند.

## TreeList

Lazy Load همزمان و Async، Cancellation، Filter با والدها، Check سه‌حالته، Icon، Indent، Keyboard، Inline Editing، MoveNode، Drag & Drop و Summary فرزندان موجود هستند.

## PivotGrid

چند Measure، Totals، Grand Total، Drill-down، Pivot Designer، Dimensionهای چندسطحی Row/Column و Calculated Measure پشتیبانی می‌شوند.

## Chart

RTChartControl نمودارهای چندسری با Legend، Hit Test، Tooltip، Click، Zoom و داده زنده دارد. RTXYChartControl محور X عددی واقعی، Zoom و Decimation را ارائه می‌کند.

## Export و Print

CSV و XLSX بدون وابستگی Runtime خارجی تولید می‌شوند. تاریخ XLSX به‌صورت Typed Excel Date ذخیره می‌شود مگر اینکه DisplayCalendarText صریحاً انتخاب شود. برای PDF هم مسیر Raster با Fidelity بالای فارسی/RTL و هم `RTSearchablePdfExporter` با Embed فونت TrueType و متن قابل Search/Copy وجود دارد. Print Preview بومی ویندوز نیز موجود است.

## Navigation و Design

RTModernForm، Ribbon گروه‌بندی‌شده و Collapsible با Shortcut، SideBar، Breadcrumb، Menu/Context/Tool/Status، Splash، Toast و Notification پیاده‌سازی شده‌اند. RT.WinForms.Design کاتالوگ کامپوننت و RT.WinForms.DesignHost پیش‌نمایش خارج از Process را ارائه می‌دهند.

## مستندات

مستندات انگلیسی در docs/components، فارسی در docs/fa و تصاویر مفهومی مشترک در docs/images قرار دارند. تصاویر Concept Preview هستند و اسکرین‌شات اجرای واقعی برنامه نیستند.

## Demo

    dotnet run --project src/RT.WinForms.Demo -f net10.0-windows

## Preview packages

    .\scripts\pack.ps1

انتشار عمومی NuGet هنوز انجام نشده است؛ انتخاب License و Validation نهایی قبل از انتشار عمومی لازم است.

## فیلتر ردیفی گرید و Summary انتخاب
- [فیلتر ردیفی و ذخیره وضعیت](docs/fa/RTGridAutoFilter.md)
- [خلاصه سلول‌های انتخاب‌شده](docs/fa/RTGridSelectionSummary.md)

## Pivot چندبعدی و خروجی Chart
- [طراح چندبعدی Pivot](docs/fa/RTPivotDesignerMulti.md)
- [خروجی و عنوان‌های Chart](docs/fa/RTChartExport.md)

## کنترل‌های تعاملی تکمیلی
- [RTSearchBox](docs/fa/RTSearchBox.md): جست‌وجوی Debounceدار با Enter، Escape و دکمه پاک‌کردن.
- [RTRangeTrackBar](docs/fa/RTRangeTrackBar.md): انتخاب بازه عددی با دو Thumb.
- [RTRatingControl](docs/fa/RTRatingControl.md): امتیازدهی ستاره‌ای با مقدار نیم‌ستاره و کنترل صفحه‌کلید.
- [RTStepProgress](docs/fa/RTStepProgress.md): نمایش روند چندمرحله‌ای افقی یا عمودی.
- [RTAvatar](docs/fa/RTAvatar.md): آواتار دایره‌ای با تصویر/حروف و وضعیت حضور.
- [RTChip](docs/fa/RTChip.md): چیپ کپسولی قابل انتخاب و حذف.

## تولید اسکرین‌شات واقعی کامپوننت‌ها
[راهنمای Design Host و تولید تصاویر Runtime](docs/fa/design-host.md)

## Banded Grid و Command Palette
- [گرید با Header گروه‌بندی‌شده](docs/fa/RTBandedGridControl.md)
- [پالت فرمان سریع](docs/fa/RTCommandPalette.md)

## مدیریت اسناد تب‌دار
- [RTDocumentManager](docs/fa/RTDocumentManager.md)

## Theme سفارشی و Undo/Redo گرید
- [ذخیره Theme و Transition](docs/fa/RTThemePersistence.md)
- [تراکنش و Undo/Redo ویرایش Grid](docs/fa/RTTransactionalGridSource.md)

## خروجی JSON و HTML
- [خروجی ساخت‌یافته Grid](docs/fa/RTStructuredExporter.md)

## ویرایشگرهای تخصصی عدد و تاریخ
- [RTCurrencyEdit](docs/fa/RTCurrencyEdit.md): ویرایشگر مبلغ با مقدار decimal، نماد ارز قابل تنظیم، تعداد اعشار و محل نمایش نماد.
- [RTPercentEdit](docs/fa/RTPercentEdit.md): ویرایشگر درصد با مقدار decimal و تبدیل مستقیم به/از مقدار کسری.
- [RTDateTimeEdit](docs/fa/RTDateTimeEdit.md): ترکیب انتخاب تاریخ شمسی/میلادی و زمان؛ مقدار داخلی همیشه DateTime میلادی باقی می‌ماند.
- [RTNullableDatePicker](docs/fa/RTNullableDatePicker.md): انتخابگر تاریخ Nullable با دکمه پاک کردن مقدار.

## Summary Footer ستونی و Layoutهای نام‌دار
- [راهنما](docs/fa/RTGridSummaryFooter.md)

## TreeListView کامل
- [جست‌وجو، مسیر و ExpandAllAsync](docs/fa/RTTreeListView.md)

## Pivot Workspace
- [طراح + Pivot + Drill-down Grid](docs/fa/RTPivotWorkspace.md)

## Property Inspector و تولید C#
- [راهنمای Design Host پیشرفته](docs/fa/RTDesignCodeGenerator.md)

## Group Interval نوع‌دار
- [گروه‌بندی تاریخ، سال/ماه، حرف اول و بازه عددی](docs/fa/RTGridGroupIntervals.md)

## Visual Studio OOP Designer
- [Companion اختیاری DesignTools](docs/fa/RTVisualStudioDesigner.md)

## ذخیره Async Editable Grid
- [Pending/Saving/Saved/Error/Conflict](docs/fa/RTAsyncGridCommitCoordinator.md)

## Dock Workspace و Ribbon Layout
- [Dock/Float/Hide با Layout JSON](docs/fa/RTDockWorkspace.md)
- [Ribbon قابل‌سفارشی‌سازی](docs/fa/RTRibbonLayout.md)

## Tooltip و Flyout
- [RTSuperToolTip](docs/fa/RTSuperToolTip.md): Tooltip غنی هماهنگ با Theme شامل عنوان، متن، آیکن اختیاری و Shortcut؛ همراه Popup Container عمومی.
- [RTFlyoutPanel](docs/fa/RTFlyoutPanel.md): پنل Flyout انیمیشنی از چهار سمت برای فیلتر، ویرایش یا ناوبری موقت.

## ListView و DataForm و PropertyGrid
- [RTListView](docs/fa/RTListView.md): ListView با رسم اختصاصی Theme، Header، ردیف یکی‌درمیان، انتخاب، تصویر کوچک و GridLine.
- [RTPropertyGrid](docs/fa/RTPropertyGrid.md): PropertyGrid هماهنگ با Theme و RTL برای پنل تنظیمات و Inspector.
- [RTDataForm](docs/fa/RTDataForm.md): فرم خودکار از Propertyهای Model که Editor مناسب می‌سازد و مقدار نوع‌دار را دوباره روی Model اعمال می‌کند.

## Lookup Async بزرگ
- [RTAsyncLookupEdit](docs/fa/RTAsyncLookupEdit.md)

## Sparkline و Gauge و KPI
- [RTSparklineControl](docs/fa/RTSparklineControl.md): نمودار کوچک Line/Area/Bar/WinLoss با حافظه محدود و Append سریع.
- [RTCircularGauge](docs/fa/RTCircularGauge.md): Gauge دایره‌ای با Min/Max/Value، زاویه قابل تنظیم و بازه‌های رنگی.
- [RTKpiCard](docs/fa/RTKpiCard.md): کارت KPI برای داشبورد شامل عنوان، مقدار اصلی، تغییر مثبت/منفی و Sparkline.

## Validation Provider و Async
- [Validation Summary و نمایش خطا روی Editor](docs/fa/RTValidationProvider.md)

## RichText و CheckedList
- [RTRichTextEdit](docs/fa/RTRichTextEdit.md): ویرایشگر Rich Text با Toolbar سبک، RTF، فایل Text، تشخیص URL و رفتار بومی Clipboard/IME.
- [RTCheckedListBox](docs/fa/RTCheckedListBox.md): CheckedListBox با Theme اختصاصی، ردیف یکی‌درمیان، Check All و دریافت مقدارهای انتخاب‌شده به‌صورت نوع‌دار.

## گزارش چاپی حرفه‌ای
- [RTGridReportDocument](docs/fa/RTGridReportDocument.md)

## MessageDialog اختصاصی
- [RTMessageDialog](docs/fa/RTMessageDialog.md)

## Computed Column و Selection پایدار Grid
- [راهنما](docs/fa/RTComputedGridSource.md)

## Binding خودکار Model به Grid
- [RTObjectGridSource](docs/fa/RTObjectGridSource.md)

## Virtual List و Pager
- [RTVirtualListView و RTDataPager](docs/fa/RTVirtualListView.md)

## PDF مستقل Raster
- [RTPdfGridExporter](docs/fa/RTPdfGridExporter.md): خروجی PDF بدون وابستگی به Printer Driver با رندر مناسب فارسی و RTL.

## انتخاب Theme و جهت رابط
- [RTThemePicker](docs/fa/RTThemePicker.md): انتخاب Skin، Density و Accent در زمان اجرا و Helper تغییر RTL/LTR.

## Server Mode Grid
- [RTServerGridControl](docs/fa/RTServerGridControl.md): اتصال مستقیم Grid به Provider صفحه‌ای Async با Cache محدود.

## Scheduler
- [RTSchedulerControl](docs/fa/RTSchedulerControl.md): نمایش ماه/هفته/روز، تقویم شمسی/میلادی، Recurrence و Resource Lane با نگهداری DateTime میلادی در مدل.
- [RTRecurrenceEdit](docs/fa/RTRecurrenceEdit.md): ویرایش رابطی قانون تکرار.
- [RTSchedulerAppointmentEdit](docs/fa/RTSchedulerAppointmentEdit.md): ویرایش کامل قرار و Dialog آماده.

## Gantt و iCalendar
- [RTGanttControl](docs/fa/RTGanttControl.md): Timeline پروژه با سلسله‌مراتب، Progress و Dependency.
- [RTSchedulerIcsExporter](docs/fa/RTSchedulerIcsExporter.md): Import/Export فایل ICS و Recurrence.

## Timeline
- [RTTimelineControl](docs/fa/RTTimelineControl.md): تاریخچه و Audit Log افقی/عمودی با تاریخ میلادی داخلی و نمایش شمسی/میلادی.


## Spreadsheet و Workbook
- [RTSpreadsheetControl و RTWorkbookControl](docs/fa/RTSpreadsheetControl.md): سلول نوع‌دار، Formula، Clipboard، Fill، چند Sheet، JSON و CSV بدون وابستگی Office.


## پکیج یکپارچه

از این مرحله به بعد روش اصلی استفاده از RT WinForms فقط یک Reference است:

```xml
<ProjectReference Include="../RT.WinForms/RT.WinForms.csproj" />
```

و بعد از انتشار NuGet:

```bash
dotnet add package RT.WinForms
```

با همین یک Reference تمام ماژول‌های Core، Controls، Grid، TreeList، Pivot، Export، Charts، Navigation، Printing، Scheduler، Spreadsheet و Design در دسترس هستند.

ساختار داخلی همچنان ماژولار می‌ماند، اما مصرف‌کننده فقط یک پکیج نصب می‌کند. در خروجی Build/Publish ممکن است چند DLL داخلی وجود داشته باشد؛ این موضوع عمدی است و باعث نگهداری و توسعه بهتر کتابخانه می‌شود.

[توضیح کامل معماری خروجی یکپارچه](docs/fa/UnifiedDistribution.md)
