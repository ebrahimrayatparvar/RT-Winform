# Custom theme persistence and transitions

![Concept illustration](../images/RTThemeCustom.svg)

`RTThemePersistence` serializes a complete theme profile to portable JSON using ARGB colors and validated metrics. `RTThemeManager.ApplyProfile` applies a custom profile. `RTThemeTransition.AnimateTo` interpolates colors and metrics through the shared UI animation scheduler.

```csharp
var profile = RTThemeProfile.FromSkin(RTSkin.Ocean, RTDensity.Compact);
RTThemePersistence.Save("theme.json", profile);

var custom = RTThemePersistence.Load("theme.json");
using var transition = RTThemeTransition.AnimateTo(custom, TimeSpan.FromMilliseconds(180));
```

Theme animation runs on the UI thread; keep the transition short when a form contains many controls.
