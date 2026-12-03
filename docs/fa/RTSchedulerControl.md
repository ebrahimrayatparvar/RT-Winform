# RTSchedulerControl

![نمای مفهومی](../images/RTSchedulerControl.svg)

کنترل زمان‌بندی با Viewهای ماه، هفته و روز. مقدار Start و End رویدادها همیشه `DateTime` میلادی باقی می‌ماند؛ با تغییر تقویم سراسری به شمسی فقط مرز ماه، عنوان‌ها و نمایش تاریخ عوض می‌شوند.

```csharp
var scheduler = new RTSchedulerControl {
    View = RTSchedulerView.Week,
    DisplayDate = DateTime.Today
};
scheduler.SetAppointments(new[] {
    new RTSchedulerAppointment(
        "جلسه برنامه‌ریزی",
        DateTime.Today.AddHours(9),
        DateTime.Today.AddHours(10))
});
```

PageUp/PageDown برای جابه‌جایی، Ctrl+T برای امروز و کلیدهای 1/2/3 برای Day/Week/Month هستند. `RTSchedulerNavigator` نوار آماده Previous/Today/Next و انتخاب View است.

نسخه فعلی برای زمان‌بندی محلی است؛ Recurrence و Resource Lane به‌صورت افزونه‌های جدا قابل توسعه هستند.
