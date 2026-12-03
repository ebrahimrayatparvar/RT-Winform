# RTRecurrenceEdit

![Concept illustration](../images/RTRecurrenceEdit.svg)

Editor for `RTRecurrenceRule`. It supports frequency, interval, optional occurrence count, optional end date and weekly day selection.

```csharp
recurrence.Value = new RTRecurrenceRule(
    RTRecurrenceFrequency.Weekly,
    Interval: 2,
    Count: 12,
    DaysOfWeek: new[] { DayOfWeek.Monday, DayOfWeek.Thursday });

recurrence.ValueChanged += (_, _) => Save(recurrence.Value);
```

The Until picker follows the global display calendar while its value remains Gregorian `DateTime`.
