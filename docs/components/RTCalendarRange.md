# RTCalendarRange
Convert a Gregorian or Persian month to a typed half-open Gregorian DateTime interval. Use StartInclusive and EndExclusive in SQL, filtering and data queries; never compare display strings. Date-only boundaries are not UTC instants.

```csharp
var range = RTCalendarRange.Month(RTCalendarKind.Persian,1403,1);
var filtered = orders.Where(o=>range.Contains(o.Date));
```