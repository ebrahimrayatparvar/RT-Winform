# RTCalendarControl
A month calendar with Gregorian/Persian switching, previous/next month navigation and selected-day highlighting. Value is a Gregorian DateTime date. Call global calendar changes on the UI thread. The Persian week begins Saturday. Month names and keyboard month shortcuts are pending.
```csharp
var calendar = new RTCalendarControl { Value = DateTime.Today };
calendar.ValueChanged += (_, _) => Console.WriteLine(calendar.Value);
```