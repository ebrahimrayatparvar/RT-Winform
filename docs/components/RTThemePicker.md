# RTThemePicker

![Concept illustration](../images/RTThemePicker.svg)

Interactive selector for the built-in RT skins, density presets and accent color. By default changes apply immediately through `RTThemeManager`.

```csharp
var picker = new RTThemePicker();
picker.Select(RTSkin.Fluent, RTDensity.Compact);
```

Use `RTUiDirection.Apply(form, true)` to recursively switch an existing control tree to RTL. Direction changes do not alter stored dates or values.
