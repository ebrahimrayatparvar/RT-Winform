# RTMaskedEdit

![Concept preview](../images/RTMaskedEdit.svg)
Theme-aware native MaskedTextBox. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTMaskedEdit { Mask = "0000/00/00" };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
