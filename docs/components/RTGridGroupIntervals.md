# Typed grid group intervals

![Concept illustration](../images/RTGridGroupIntervals.svg)

`RTGroupDescriptor` removes the old string-only grouping limitation. Group by raw typed values, calendar date, display-calendar year, display-calendar year/month, first letter or numeric ranges.

```csharp
view.SetGroupDescriptors(new[] {
    new RTGroupDescriptor("Date", RTGroupInterval.YearMonth, Caption: "Month"),
    new RTGroupDescriptor("Region"),
    new RTGroupDescriptor("Total", RTGroupInterval.NumericRange, NumericRangeSize: 100m)
});
```

Year and YearMonth honor the active Gregorian/Persian display calendar while source DateTime values remain unchanged. Grid view state persists interval descriptors.
