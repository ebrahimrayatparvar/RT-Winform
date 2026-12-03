# RTCommandSurfaceBuilder

با این Builder می‌توان MenuStrip، ContextMenu و ToolBar را از یک `RTCommandRegistry` ساخت و Click handler یا منطق Enabled/Checked را در چند محل تکرار نکرد.

`RTCommandSurfaceNode` سه نوع Command، Submenu و Separator دارد. Caption پویا، Enabled، Checked و Visible از خود `RTCommand` می‌آیند و `RTCommandBindingManager` همه Surfaceها را همگام نگه می‌دارد.

```csharp
var nodes = new[] {
    RTCommandSurfaceNode.Menu("File",
        RTCommandSurfaceNode.Command("document.save"),
        RTCommandSurfaceNode.Separator(),
        RTCommandSurfaceNode.Command("application.exit"))
};

RTCommandSurfaceBuilder.Build(menuStrip, commands, bindings, nodes);
RTCommandSurfaceBuilder.Build(contextMenu, commands, bindings, nodes[0].Children!);
```

اگر یک Surface متن ثابت متفاوتی لازم دارد می‌توان `RTCommandSurfaceNode.Command(id, "Custom text")` استفاده کرد.

Registry و BindingManager توسط Builder Dispose نمی‌شوند؛ BindingManager باید همراه Form اصلی Dispose شود.