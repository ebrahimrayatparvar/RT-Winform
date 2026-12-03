# RTRepositoryEditors

![Concept preview](../images/RTRepositoryEditors.svg)

Repository factories now cover text, numeric, checkbox, typed lookup, calendar-aware date, image and button columns. `RTEditableGridControl.BindEditable` accepts a repository factory dictionary and `SetRepository` can replace an editor later.

```csharp
grid.BindEditable(source, columns, new Dictionary<string,Func<DataGridViewColumn>> {
    ["Status"] = () => RTRepositoryEditors.Lookup("Status", "Status", typeof(int), statuses),
    ["Date"] = () => RTRepositoryEditors.Date("Date", "Date"),
    ["Total"] = () => RTRepositoryEditors.Numeric("Total", "Total", 2)
});
```

The date editor stores Gregorian DateTime and only changes its display/parser according to the active RT calendar.
