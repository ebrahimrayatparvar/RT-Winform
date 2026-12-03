# RTFlowLayoutPanel

![نمای مفهومی](../images/RTFlowLayoutPanel.svg)

FlowLayoutPanel با Double Buffer و هماهنگ با Theme. ویژگی `AlternateSurface` رنگ سطح دوم Theme را اعمال می‌کند و `UseThemePadding` فاصله داخلی را از Density فعال می‌گیرد.

```csharp
var panel = new RTFlowLayoutPanel {
    AutoScroll = true,
    AlternateSurface = true,
    UseThemePadding = true
};
```

رفتار اصلی FlowLayoutPanel ویندوز حفظ می‌شود.
