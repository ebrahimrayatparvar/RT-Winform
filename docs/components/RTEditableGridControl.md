# RTEditableGridControl

![Concept preview](../images/RTEditableGridControl.svg)

Virtual-mode editing through `IRTEditableGridSource`. `RTEditableGridSource<T>` uses explicit typed getters/setters and missing setters make columns read-only. Parsing respects the active Gregorian/Persian display calendar.

Repository editors are integrated through the optional repository dictionary or `SetRepository`. Built-in factories include Text, Numeric, Check, Lookup, Date, Image, Button, Link and Progress cells.

```csharp
grid.BindEditable(source, columns, new Dictionary<string, Func<DataGridViewColumn>> {
    ["Active"] = () => RTRepositoryEditors.Check("Active", "Active"),
    ["Status"] = () => RTRepositoryEditors.Lookup("Status", "Status", typeof(int), statuses),
    ["Date"] = () => RTRepositoryEditors.Date("Date", "Date")
});
```

The source remains responsible for persistence and concurrency policy, so applications can implement optimistic concurrency, transactions, remote saves or offline updates without coupling those policies to the grid UI.
