# RTTileView

![Concept illustration](../images/RTTileView.svg)

Responsive, scrollable owner-drawn tile surface for dashboards, launchers and card-style navigation. Tiles expose key, title, subtitle, optional image and tag.

```csharp
tiles.SetItems(new[] {
    new RTTileItem("orders", "Orders", "1,240 open records"),
    new RTTileItem("reports", "Reports", "Sales and inventory")
});
tiles.ItemActivated += (_, e) => Open(e.Item.Key);
```

The layout wraps according to available width, mirrors column order in RTL, supports mouse hover/selection, arrow-key navigation and Enter/Space activation.
