# RTTheme / RTThemeManager

![Theme preview](../images/RTTheme.svg)

The theme engine now exposes a full profile: base theme colors, semantic palette, density-aware metrics and font family. Built-in skins are ModernLight, ModernDark, Flat, Classic, Fluent, HighContrast, Ocean, Emerald and Rose. `ApplyAccent` changes the accent while retaining the current profile.

```csharp
RTThemeManager.Apply(RTSkin.Fluent, RTDensity.Compact);
RTThemeManager.ApplyAccent(Color.MediumPurple);
```

Existing controls can continue reading `RTThemeManager.Current`; richer controls can use `RTThemeManager.Profile.Palette` and `.Metrics`.
