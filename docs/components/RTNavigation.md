# Navigation
RTSideBar.AddItem, RTRibbonControl.AddPage/AddCommand and RTBreadcrumb.SetPath provide simple themed navigation and command composition. Ribbon uses tabs and flow layout; advanced ribbon groups, keyboard key tips, customization and docking remain pending.
```csharp
var page = ribbon.AddPage("Home");
ribbon.AddCommand(page, "Save", Save);
```