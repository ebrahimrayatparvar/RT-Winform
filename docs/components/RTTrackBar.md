# RTTrackBar

![Concept preview](../images/RTTrackBar.svg)
Theme-aware native TrackBar. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTTrackBar { Maximum = 100 };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
