# RTFlowLayoutPanel

![Concept preview](../images/RTFlowLayoutPanel.svg)
Theme-aware native FlowLayoutPanel. Inherits its public properties and events; theme changes update surface and foreground colors. Custom chrome and complete designer/accessibility verification remain pending.

```csharp
var control = new RTFlowLayoutPanel { AutoScroll = true };
form.Controls.Add(control);
```
Call RTThemeManager.Apply on the UI thread. Dispose the control with its parent.
