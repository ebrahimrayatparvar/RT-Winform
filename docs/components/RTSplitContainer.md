# RTSplitContainer

![Concept preview](../images/RTSplitContainer.svg)
Theme-aware native SplitContainer. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTSplitContainer { Dock = DockStyle.Fill };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
