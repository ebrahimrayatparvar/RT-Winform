# RTSchedulerAgendaView

![Concept illustration](../images/RTSchedulerAgendaView.svg)

List-style agenda for the occurrences produced by an attached `RTSchedulerControl`. It expands recurrence rules only for the configured `From` + `Days` range and follows the global Gregorian/Persian display calendar.

```csharp
var agenda = new RTSchedulerAgendaView {
    Dock = DockStyle.Fill,
    From = DateTime.Today,
    Days = 45
};
agenda.Attach(scheduler);
agenda.AppointmentActivated += (_, e) =>
    Open(e.Appointment.Id, e.OccurrenceStart, e.OccurrenceEnd);
```

The scheduler editing API is cancellable:

```csharp
scheduler.AppointmentChanging += (_, e) => {
    if (Conflicts(e.Proposed)) e.Cancel = true;
};

scheduler.MoveAppointment(id, TimeSpan.FromMinutes(30), "room-b");
scheduler.ResizeAppointment(id, newStart, newEnd);
```
