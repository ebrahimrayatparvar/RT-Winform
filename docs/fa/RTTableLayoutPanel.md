# RTTableLayoutPanel

![نمای مفهومی](../images/RTTableLayoutPanel.svg)

چیدمان جدولی Double Buffer شده با رنگ و فاصله‌های Theme. `AlternateSurface` سطح دوم و `UseThemePadding` Padding متناسب با Density را فعال می‌کند.

```csharp
var layout = new RTTableLayoutPanel {
    ColumnCount = 2,
    UseThemePadding = true
};
```

تمام حالت‌های استاندارد اندازه‌گذاری Row و Column ویندوز همچنان در دسترس هستند.
