# RTTimeSpanEdit

Typed duration editor for days, hours, minutes and seconds. The public value remains a real `TimeSpan`; the UI never stores a formatted duration string as data.

```csharp
duration.AllowNegative = true;
duration.Minimum = TimeSpan.FromDays(-30);
duration.Maximum = TimeSpan.FromDays(365);
duration.Value = TimeSpan.FromDays(2) + TimeSpan.FromHours(5);
```

The sign button toggles positive/negative duration. Part editors enforce 0–23 hours and 0–59 minutes/seconds while the day component holds the whole-day portion.
