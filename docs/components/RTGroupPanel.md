# RTGroupPanel

![Concept preview](../images/RTGroupPanel.svg)
Theme-aware native GroupBox. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTGroupPanel { Text = "Settings" };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
