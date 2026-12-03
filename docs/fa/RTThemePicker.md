# RTThemePicker

![نمای مفهومی](../images/RTThemePicker.svg)

کنترل انتخاب Skin، Density و Accent در زمان اجرا. تغییرات به‌صورت پیش‌فرض مستقیماً از طریق `RTThemeManager` اعمال می‌شوند.

```csharp
picker.Select(RTSkin.Fluent, RTDensity.Compact);
RTUiDirection.Apply(this, true);
```

تغییر RTL/LTR فقط جهت رابط کاربری را عوض می‌کند و مقدار تاریخ یا داده داخلی را تغییر نمی‌دهد.
