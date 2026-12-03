# RTPictureBox

![Concept preview](../images/RTPictureBox.svg)
Theme-aware native PictureBox. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTPictureBox { Width = 100 };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
