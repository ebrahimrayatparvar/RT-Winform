# RTSchedulerIcsExporter

Writes scheduler appointments to an RFC 5545-style iCalendar stream without an external runtime package.

```csharp
RTSchedulerIcsExporter.Write(
    "schedule.ics",
    scheduler.Appointments);
```

Local/unspecified DateTime values are written as floating local date-times; UTC values use a trailing `Z`. Daily, Weekly, Monthly and Yearly recurrence rules map to `RRULE` with interval, count/until and weekly `BYDAY` values. Resource keys are preserved as `X-RT-RESOURCE`.

The exporter does not mutate Gregorian appointment values or convert them to the UI display calendar.
