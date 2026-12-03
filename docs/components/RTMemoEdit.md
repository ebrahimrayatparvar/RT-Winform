# RTMemoEdit

![Concept preview](../images/RTMemoEdit.svg)
Theme-aware native TextBox. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTMemoEdit { Height = 100 };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
