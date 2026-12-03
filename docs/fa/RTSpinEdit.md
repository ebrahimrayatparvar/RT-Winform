# RTSpinEdit

![نمای مفهومی](../images/RTSpinEdit.svg)

ویرایشگر عددی سبک بر پایه `NumericUpDown` بومی ویندوز، با Range، Increment و DecimalPlaces و امکانات تکمیلی RT:

- انتخاب کامل متن هنگام Focus و Ctrl+A
- تغییر مقدار با MouseWheel به‌صورت قابل تنظیم
- تعیین تعداد Step هر حرکت Wheel
- افزایش سرعت با Ctrl
- حفظ رفتار استاندارد NumericUpDown

```csharp
var price = new RTSpinEdit {
    Minimum = 0,
    Maximum = 1_000_000,
    DecimalPlaces = 2,
    Increment = 0.25m,
    MouseWheelSteps = 2
};
```

برای ظاهر کاملاً گرد و امکانات Prefix/Suffix از `RTNumericEdit` استفاده کنید.
