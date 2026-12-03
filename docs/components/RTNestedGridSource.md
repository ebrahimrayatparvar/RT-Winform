# RTNestedGridSource

Expandable grouping across up to 16 columns, with typed group intervals, stable group rows and optional typed summary values per group.

Group summaries are cached per group/column/summary-kind after their first calculation. Expanding and collapsing groups therefore does not recalculate unchanged aggregate values.

If source values change while the grouping structure remains valid, call `InvalidateSummaries()`. If grouping-column values or row count change, recreate the grouped source so the group tree can be rebuilt from the new source shape.

```csharp
var view = new RTNestedGridSource(
    source,
    new[] { "Region", "Product" },
    "Region",
    new[] { new RTGroupSummary("Total", RTSummaryKind.Sum) });

grid.SetSource(view, columns);

grid.CellDoubleClick += (_, e) =>
{
    if (e.RowIndex >= 0 && view.IsGroupRow(e.RowIndex))
    {
        view.Toggle(e.RowIndex);
        grid.RefreshRows();
    }
};

// After editing a non-grouping value in the underlying source:
view.InvalidateSummaries();
grid.RefreshRows();
```

For typed grouping, use `RTGroupDescriptor` with `Value`, `Date`, `Year`, `YearMonth`, `FirstLetter` or `NumericRange`.
