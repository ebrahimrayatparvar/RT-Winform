# RTRadioButton

![Concept preview](../images/RTRadioButton.svg)
Theme-aware native RadioButton. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTRadioButton { Checked = true };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
