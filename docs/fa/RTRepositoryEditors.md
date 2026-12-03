# RTRepositoryEditors

![نمای مفهومی](../images/RTRepositoryEditors.svg)

Repository Editorهای Grid شامل متن، عدد، CheckBox، Lookup نوع‌دار، تاریخ، زمان، رنگ، تصویر، دکمه، لینک و Progress هستند.

```csharp
grid.SetRepository("Date", () => RTRepositoryEditors.Date("Date", "تاریخ"));
grid.SetRepository("Time", () => RTRepositoryEditors.Time("Time", "زمان"));
grid.SetRepository("Color", () => RTRepositoryEditors.Color("Color", "رنگ"));
```

تاریخ در مدل و پایگاه داده همچنان `DateTime` میلادی باقی می‌ماند و فقط نمایش/ورود آن از تقویم سراسری RT پیروی می‌کند. زمان از `TimeOnly` استفاده می‌کند. رنگ با نام رنگ یا قالب‌های `#RRGGBB` و `#AARRGGBB` قابل ورود است.
