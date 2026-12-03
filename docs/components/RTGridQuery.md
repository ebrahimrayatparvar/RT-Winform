# RTGridQuery

Typed filtering and stable multi-column comparison for in-memory sources. Filters keep actual typed values rather than formatted strings; DateTime/DateOnly text parsing follows the active display calendar.

```csharp
var filter = RTGridQuery.Compile(selectors, new[] {
    new RTFilter("Total", RTFilterOperator.Greater, 100m)
});
var sort = RTGridQuery.Compare(selectors, new[] {
    new RTSort("Date", true), new RTSort("Total")
});
source.ApplyQuery(filter, sort);
```

For nested AND/OR/NOT use `RTFilterExpression` / `RTFilterBuilder`. For remote data implement `IRTPageProvider` and translate its typed `RTFilter` / `RTSort` request into your server query.
