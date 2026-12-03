# RTTableLayoutPanel

![Concept preview](../images/RTTableLayoutPanel.svg)
Theme-aware native TableLayoutPanel. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTTableLayoutPanel { ColumnCount = 2 };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
