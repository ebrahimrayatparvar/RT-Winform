# RTGridView<T>
Composite virtual grid with interactive right-click column filter/group commands, Shift-click multi-column sorting, summary footer, conditional styling and layout retention during queries. Bind a stable list and typed selectors. Grouping currently supports one string column. Conditional predicates run during formatting and must be fast. The footer aggregates the filtered underlying rows, not group headers. This generic control is intended for code-based composition; designer support is pending.

```csharp
var view = new RTGridView<Order>();
view.Bind(orders, selectors, columns);
view.SetSummary("Total", RTSummaryKind.Sum);
view.AddConditionalRule(new("Total", v => v is decimal d && d > 1000, Color.DarkGreen, Color.Honeydew));
```