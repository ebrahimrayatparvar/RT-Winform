# RTSchedulerAgendaView

![نمای مفهومی](../images/RTSchedulerAgendaView.svg)

نمای لیستی Agenda برای Occurrenceهای واقعی `RTSchedulerControl`. Recurrence فقط برای بازه `From + Days` باز می‌شود و تاریخ‌ها از تقویم نمایشی سراسری پیروی می‌کنند.

```csharp
agenda.Attach(scheduler);
agenda.From = DateTime.Today;
agenda.Days = 45;
```

ویرایش Appointment نیز قابل لغو است. رویداد `AppointmentChanging` قبل از ثبت مقدار پیشنهادی اجرا می‌شود و متدهای `MoveAppointment` و `ResizeAppointment` برای تغییر زمان وجود دارند.
