# RTEditableGridControl
Virtual-mode editing through IRTEditableGridSource. BindEditable accepts typed columns and an editable source. RTEditableGridSource<T> uses explicit getters and setters; each setter returns the replacement row. Missing setters make columns read-only. Parsing respects the active display calendar for date text. Setter failures produce row error text. This is native text-cell editing; specialized repository editors, transactional validation and remote update concurrency are pending.

```csharp
var source = new RTEditableGridSource<Order>(orders, getters, setters);
grid.BindEditable(source, columns);
```