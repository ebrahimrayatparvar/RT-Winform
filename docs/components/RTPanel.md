# RTPanel

![Concept preview](../images/RTPanel.svg)
Double-buffered themed Panel. Supports Dock, Anchor, Padding, AutoScroll and Controls.

```csharp
var panel = new RTPanel { Dock = DockStyle.Fill, Padding = new Padding(12) };
panel.Controls.Add(new RTTextBox());
```
Custom borders, shadows and collapsible group containers are planned.