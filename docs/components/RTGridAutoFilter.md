# RTGrid auto-filter row and view state

![Concept illustration](../images/RTGridAutoFilter.svg)

`RTGridView<T>.ShowAutoFilterRow` exposes one quick filter editor per column. Strings use contains by default. Numeric/date values use equality by default and accept `>`, `>=`, `<`, `<=`, `=`, `!=`, `null` and `!null`. Dates are parsed through the active Gregorian/Persian display calendar while the underlying values remain typed.

`CaptureState()` and `RestoreState(json)` persist layout, search text, typed filters, auto filters, distinct selections, sorts and grouping. State is intended for trusted application settings, not as a security boundary.

```csharp
view.ShowAutoFilterRow = true;
var json = view.CaptureState();
File.WriteAllText("orders-grid.json", json);
view.RestoreState(File.ReadAllText("orders-grid.json"));
```
