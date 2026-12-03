# RTTabControl

![Concept preview](../images/RTTabControl.svg)
Theme-aware native TabControl. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTTabControl { Dock = DockStyle.Fill };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
