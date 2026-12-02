# RTGridQuery
Compile AND-combined typed column filters and stable multi-column comparison delegates for RTMemoryGridSource. Values must match the column type. Text matching ignores case; DateTime and DateOnly input is parsed in the active display calendar. RTGridFilterDialog provides a native per-column editor with Apply/Clear/Cancel.

```csharp
var filter = RTGridQuery.Compile(selectors, new[] { new RTFilter("Total", RTFilterOperator.Greater, 100m) });
var sort = RTGridQuery.Compare(selectors, new[] { new RTSort("Date", true), new RTSort("Total") });
source.ApplyQuery(filter, sort);
grid.RefreshRows();
```
Nested OR expressions and server-side translation remain pending.