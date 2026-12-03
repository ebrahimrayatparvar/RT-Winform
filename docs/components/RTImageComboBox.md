# RTImageComboBox

Owner-drawn themed combo box for keyed items with an optional image or accent swatch.

```csharp
imageCombo.SetItems(new[] {
    new RTImageComboItem(1, "Critical", Accent: Color.IndianRed),
    new RTImageComboItem(2, "Normal", Accent: Color.SeaGreen)
});
imageCombo.Value = 2;
```

`Value` stores the item key. Item images are caller-owned and are never disposed by the control. Rendering follows RT theme, DPI and RTL direction.
