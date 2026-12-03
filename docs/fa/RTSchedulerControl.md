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

تکرار رویدادها برای Daily، Weekly، Monthly و Yearly با Interval، Count/Until و روزهای هفته پشتیبانی می‌شود. Occurrenceها فقط برای بازه نمایشی تولید می‌شوند.

در View روز و هفته Resource Lane نیز وجود دارد:

```csharp
scheduler.SetResources(new[] {
    new RTSchedulerResource("room-a", "اتاق A"),
    new RTSchedulerResource("room-b", "اتاق B")
});

scheduler.AddAppointment(new RTSchedulerAppointment(
    "جلسه روزانه",
    DateTime.Today.AddHours(9),
    DateTime.Today.AddHours(10),
    recurrence: new RTRecurrenceRule(RTRecurrenceFrequency.Daily, Count: 10),
    resourceKey: "room-a"));
```

رویداد `AppointmentActivated` علاوه بر Appointment مادر، Start و End همان Occurrence را برمی‌گرداند.
