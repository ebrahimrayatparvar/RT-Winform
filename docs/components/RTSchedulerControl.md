# RTSchedulerControl

![Concept illustration](../images/RTSchedulerControl.svg)

Calendar-aware scheduler with Month, Week and Day views. Appointments always keep typed Gregorian `DateTime` values internally. When the global RT display calendar switches to Persian, month boundaries, labels and navigation follow the Persian calendar without mutating appointment data.

## Appointments, recurrence and resources

`RTSchedulerAppointment` supports optional `RTRecurrenceRule` and `ResourceKey`.

```csharp
scheduler.SetResources(new[] {
    new RTSchedulerResource("room-a", "Room A", Color.RoyalBlue),
    new RTSchedulerResource("room-b", "Room B", Color.MediumPurple)
});

scheduler.SetAppointments(new[] {
    new RTSchedulerAppointment(
        "Planning",
        DateTime.Today.AddHours(9),
        DateTime.Today.AddHours(10),
        recurrence: new RTRecurrenceRule(
            RTRecurrenceFrequency.Weekly,
            Interval: 1,
            Count: 8,
            DaysOfWeek: new[] { DayOfWeek.Monday, DayOfWeek.Wednesday }),
        resourceKey: "room-a")
});
```

Week and Day views create resource lanes when resources are configured. Recurring occurrences are expanded only for the visible interval; the source appointment keeps its original Gregorian start/end values. `AppointmentActivated` exposes both the source appointment and the concrete `OccurrenceStart` / `OccurrenceEnd`.

`RTRecurrenceEdit` provides a ready-made recurrence UI for None, Daily, Weekly, Monthly and Yearly rules, interval, occurrence count, until date and weekly day selection.

## Navigation

PageUp/PageDown navigate, Ctrl+T returns to today, and 1/2/3 switch Day/Week/Month. `RTSchedulerNavigator` provides Previous/Today/Next and view selection.

Month and lane layout mirror in RTL. Persian day/month labels follow the global display calendar.

The recurrence expander uses an internal safety limit to avoid unbounded occurrence generation.
