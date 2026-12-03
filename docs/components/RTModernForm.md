# RTModernForm

Borderless themed application form with custom title bar, minimize/maximize/close buttons, drag-to-move, double-click maximize, native resize hit zones, DPI scaling and RTL caption placement. Add normal content controls to the form; the title bar remains on top.

```csharp
var form = new RTModernForm { Text = "Dashboard" };
form.Controls.Add(new RTPanel { Dock = DockStyle.Fill });
```
