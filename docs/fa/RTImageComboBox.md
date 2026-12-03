# RTImageComboBox

ComboBox رسم‌شده با Theme برای آیتم‌های Keyدار که می‌توانند Image یا Accent Color داشته باشند.

```csharp
imageCombo.SetItems(new[] {
    new RTImageComboItem(1, "Critical", Accent: Color.IndianRed),
    new RTImageComboItem(2, "Normal", Accent: Color.SeaGreen)
});
```

`Value` همان Key آیتم است. Image توسط برنامه میزبان مدیریت می‌شود و کنترل آن را Dispose نمی‌کند. DPI و RTL نیز رعایت می‌شوند.
