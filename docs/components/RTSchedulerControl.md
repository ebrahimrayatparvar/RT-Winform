# RTSchedulerControl

![Concept illustration](../images/RTSchedulerControl.svg)

Calendar-aware scheduler with Month, Week and Day views. Appointments always keep typed Gregorian `DateTime` values internally. When the global RT display calendar switches to Persian, month boundaries, date labels and navigation follow the Persian calendar without mutating appointment data.

```csharp
var scheduler = new RTSchedulerControl {
    View = RTSchedulerView.Week,
    DisplayDate = DateTime.Today
};
scheduler.SetAppointments(new[] {
    new RTSchedulerAppointment("Planning",
        DateTime.Today.AddHours(9),
        DateTime.Today.AddHours(10),
        Color.RoyalBlue)
});
scheduler.AppointmentActivated += (_, e) => OpenAppointment(e.Appointment.Id);
```

Keyboard shortcuts: PageUp/PageDown navigate, Ctrl+T returns to today, and 1/2/3 switch Day/Week/Month. `RTSchedulerNavigator` provides ready-made previous/today/next and view controls.

Appointments use end-exclusive time logic for day placement.

Recurring appointments support Daily, Weekly, Monthly and Yearly rules with interval, optional count/until limits and optional weekday sets for weekly recurrence. Recurrences are expanded only for the visible range.

Resource lanes are available in Day/Week views:

```csharp
scheduler.SetResources(new[] {
    new RTSchedulerResource("room-a", "Room A", Color.RoyalBlue),
    new RTSchedulerResource("room-b", "Room B", Color.MediumPurple)
});

scheduler.AddAppointment(new RTSchedulerAppointment(
    "Daily standup",
    DateTime.Today.AddHours(9),
    DateTime.Today.AddHours(9.5),
    recurrence: new RTRecurrenceRule(RTRecurrenceFrequency.Daily, Count: 10),
    resourceKey: "room-a"));
```

`AppointmentActivated` reports both the source appointment and the concrete occurrence Start/End.
