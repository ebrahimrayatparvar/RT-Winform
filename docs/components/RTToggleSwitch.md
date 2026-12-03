# RTToggleSwitch

![Concept preview](../images/RTToggleSwitch.svg)
Owner-drawn two-state visual switch based on CheckBox. Supports Checked, CheckedChanged, Text, AutoCheck, keyboard interaction and RTL. Use ThreeState=false (default); indeterminate rendering is not implemented.

```csharp
var toggle = new RTToggleSwitch { Text = "Enabled", Checked = true };
toggle.CheckedChanged += (_, _) => Console.WriteLine(toggle.Checked);
```
Animation, hover states and accessibility verification are planned.