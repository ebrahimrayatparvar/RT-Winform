# RTNestedGridSource

![نمای مفهومی](../images/RTNestedGridSource.svg)

`RTNestedGridSource` برای گروه‌بندی چندسطحی Grid تا ۱۶ ستون استفاده می‌شود و از باز/بسته‌کردن گروه‌ها، Group Interval نوع‌دار و Summaryهای گروهی پشتیبانی می‌کند.

## Cache خلاصه‌ها

Summary هر گروه بعد از اولین محاسبه Cache می‌شود. بنابراین باز و بسته کردن گروه‌ها باعث محاسبه دوباره Sum، Average، Minimum و Maximum نمی‌شود.

اگر مقدارهای منبع تغییر کردند ولی ساختار گروه‌بندی ثابت ماند، کافی است:

```csharp
view.InvalidateSummaries();
grid.RefreshRows();
```

را اجرا کنید.

اگر تعداد ردیف‌ها یا مقدار ستون‌هایی که بر اساس آن‌ها Group ساخته شده تغییر کرد، باید `RTNestedGridSource` دوباره ساخته شود تا درخت گروه‌ها نیز از نو ایجاد شود.

## نمونه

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
```

برای گروه‌بندی نوع‌دار می‌توان از `RTGroupDescriptor` با حالت‌های `Value`، `Date`، `Year`، `YearMonth`، `FirstLetter` و `NumericRange` استفاده کرد.

تصویر بالا نمای مفهومی مستندات است و اسکرین‌شات اجرای واقعی برنامه نیست.
