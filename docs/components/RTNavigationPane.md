# RTNavigationPane

![Concept illustration](../images/RTNavigationPane.svg)

Application navigation container with a themed vertical menu and a single active content page. Pages have stable keys, captions and optional `RTVectorIcon` icons that are re-rendered with the current theme color.

```csharp
var pane = new RTNavigationPane { Dock = DockStyle.Fill };
pane.AddPage("dashboard", "Dashboard", dashboardControl, dashboardIcon);
pane.AddPage("orders", "Orders", ordersControl, ordersIcon);
pane.SelectPage("orders");
pane.Collapsed = true;
```

Collapsed mode switches captions to compact initials while retaining icons. Content controls can optionally be disposed when removed.
