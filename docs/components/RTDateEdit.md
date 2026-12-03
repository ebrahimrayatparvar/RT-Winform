# RTDateEdit

![Concept preview](../images/RTDateEdit.svg)
A text-based nullable DateTime editor. Gregorian is the default. Switch the display calendar on the UI thread using `RTCalendar.Apply(RTCalendarKind.Persian)`. `Value` remains a DateTime. Valid input uses yyyy/MM/dd; Persian and Arabic digits are accepted. Invalid input cancels validation. Changing a date creates a date-only value at midnight; unchanged dates preserve the original value. Calendar changes discard uncommitted input. A popup calendar, culture-aware formatting, error feedback and supported-range handling are pending.

```csharp
var editor = new RTDateEdit { Value = new DateTime(2026, 12, 3) };
RTCalendar.Apply(RTCalendarKind.Persian);
```

Date-only values are not UTC instants; applications should explicitly handle time zones for timestamps.