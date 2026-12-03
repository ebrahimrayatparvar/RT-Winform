# RTSchedulerIcsExporter

Reads and writes scheduler appointments using an RFC 5545-style iCalendar subset without an external runtime package.

```csharp
RTSchedulerIcsExporter.Write(
    "schedule.ics",
    scheduler.Appointments);
```

Local/unspecified DateTime values are written as floating local date-times; UTC values use a trailing `Z`. Daily, Weekly, Monthly and Yearly recurrence rules map to `RRULE` with interval, count/until and weekly `BYDAY` values. Resource keys are preserved as `X-RT-RESOURCE`.

`Read` / `Read(string)` import the same VEVENT subset, including UID, dates, summary, location, resource key and recurrence rule, enabling round-trip workflows.\n\nThe importer/exporter does not mutate Gregorian appointment values or convert them to the UI display calendar.
