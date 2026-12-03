# RTSchedulerIcsExporter

خواندن و نوشتن Appointmentهای Scheduler با زیرمجموعه استاندارد iCalendar و پسوند `.ics` بدون وابستگی Runtime خارجی.

```csharp
RTSchedulerIcsExporter.Write("schedule.ics", scheduler.Appointments);
```

متدهای `Read` نیز UID، DTSTART/DTEND، SUMMARY، LOCATION، Resource و RRULE تولیدشده توسط RT را دوباره به Appointment تبدیل می‌کنند. Recurrenceهای Daily/Weekly/Monthly/Yearly به RRULE تبدیل می‌شوند و ResourceKey در فیلد `X-RT-RESOURCE` نگهداری می‌شود. داده تاریخ همان Gregorian DateTime است و تقویم نمایشی شمسی روی فایل اعمال نمی‌شود.
