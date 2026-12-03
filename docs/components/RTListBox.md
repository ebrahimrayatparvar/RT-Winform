# RTListBox

![Concept preview](../images/RTListBox.svg)
Theme-aware native ListBox. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTListBox { SelectionMode = SelectionMode.One };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
