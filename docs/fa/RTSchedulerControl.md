# RTSchedulerControl

![نمای مفهومی](../images/RTSchedulerControl.svg)

کنترل زمان‌بندی با نمای ماه، هفته و روز. Start و End رویدادها همیشه `DateTime` میلادی باقی می‌مانند؛ تغییر تقویم سراسری فقط نمایش، مرز ماه و Navigation را شمسی می‌کند.

## تکرار و Resource

`RTSchedulerAppointment` دارای `RTRecurrenceRule` و `ResourceKey` اختیاری است.

```csharp
scheduler.SetResources(new[] {
    new RTSchedulerResource("room-a", "اتاق A", Color.RoyalBlue),
    new RTSchedulerResource("room-b", "اتاق B", Color.MediumPurple)
});

scheduler.SetAppointments(new[] {
    new RTSchedulerAppointment(
        "جلسه برنامه‌ریزی",
        DateTime.Today.AddHours(9),
        DateTime.Today.AddHours(10),
        recurrence: new RTRecurrenceRule(
            RTRecurrenceFrequency.Weekly,
            Interval: 1,
            Count: 8,
            DaysOfWeek: new[] { DayOfWeek.Saturday, DayOfWeek.Monday }),
        resourceKey: "room-a")
});
```

در Viewهای Day و Week برای Resourceها Lane جدا ساخته می‌شود. Occurrenceهای تکرارشونده فقط برای بازه نمایشی محاسبه می‌شوند و مقدار اصلی Appointment تغییر نمی‌کند. رویداد `AppointmentActivated` علاوه بر رکورد اصلی، زمان واقعی همان Occurrence را می‌دهد.

`RTRecurrenceEdit` رابط آماده برای Daily/Weekly/Monthly/Yearly، Interval، Count، Until و روزهای هفته است.

PageUp/PageDown برای جابه‌جایی، Ctrl+T برای امروز و 1/2/3 برای Day/Week/Month هستند. Layout در RTL نیز Mirror می‌شود.
