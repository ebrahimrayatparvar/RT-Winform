# RTRepositoryEditors

![Concept preview](../images/RTRepositoryEditors.svg)

Repository factories cover text, numeric, checkbox, typed lookup, Gregorian-backed calendar date, TimeOnly, color, image, button, link and progress columns. `RTEditableGridControl.BindEditable` accepts repository factories and `SetRepository` can replace an editor at runtime.

```csharp
grid.BindEditable(source, columns, new Dictionary<string,Func<DataGridViewColumn>> {
    ["Status"] = () => RTRepositoryEditors.Lookup("Status", "Status", typeof(int), statuses),
    ["Date"] = () => RTRepositoryEditors.Date("Date", "Date"),
    ["Time"] = () => RTRepositoryEditors.Time("Time", "Time"),
    ["Color"] = () => RTRepositoryEditors.Color("Color", "Color"),
    ["Total"] = () => RTRepositoryEditors.Numeric("Total", "Total", 2),
    ["Progress"] = () => RTRepositoryEditors.Progress("Progress", "Progress")
});
```

Date values remain typed Gregorian `DateTime`; only display and parsing follow the active RT calendar. Time values use `TimeOnly`. Color values accept named colors and `#RRGGBB` / `#AARRGGBB` text and display a swatch.
