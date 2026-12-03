# RTSchedulerAppointmentEdit

![Concept illustration](../images/RTSchedulerAppointmentEdit.svg)

Composite editor for `RTSchedulerAppointment`: title, start/end, location, resource, accent and recurrence.

```csharp
var editor = new RTSchedulerAppointmentEdit();
editor.SetResources(resources);
editor.Value = appointment;

if (editor.IsValid)
    Save(editor.Value);
```

`RTSchedulerAppointmentDialog.TryEdit` wraps the editor in a ready-made modal dialog with validation.

```csharp
if (RTSchedulerAppointmentDialog.TryEdit(this, appointment, scheduler.Resources, out var updated))
    Save(updated);
```

Start/end use `RTDateTimeEdit`: display follows the global Gregorian/Persian calendar while values remain Gregorian `DateTime`.
