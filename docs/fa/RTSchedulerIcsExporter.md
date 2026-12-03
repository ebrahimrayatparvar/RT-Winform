# RTSchedulerIcsExporter

خروجی Appointmentهای Scheduler به فایل استاندارد iCalendar با پسوند `.ics` بدون وابستگی Runtime خارجی.

```csharp
RTSchedulerIcsExporter.Write("schedule.ics", scheduler.Appointments);
```

Recurrenceهای Daily/Weekly/Monthly/Yearly به RRULE تبدیل می‌شوند و ResourceKey در فیلد `X-RT-RESOURCE` نگهداری می‌شود. داده تاریخ همان Gregorian DateTime است و تقویم نمایشی شمسی روی فایل خروجی اعمال نمی‌شود.
