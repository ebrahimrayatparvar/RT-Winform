# RTCommandSurfaceBuilder

Build menu strips, context menus and toolbars from one `RTCommandRegistry` instead of duplicating click handlers and state logic.

`RTCommandSurfaceNode` supports command items, submenus and separators. Commands still own their dynamic caption, enabled, checked and visible state; `RTCommandBindingManager` synchronizes each generated surface.

```csharp
var nodes = new[] {
    RTCommandSurfaceNode.Menu("File",
        RTCommandSurfaceNode.Command("document.save"),
        RTCommandSurfaceNode.Separator(),
        RTCommandSurfaceNode.Command("application.exit"))
};

RTCommandSurfaceBuilder.Build(menuStrip, commands, bindings, nodes);
RTCommandSurfaceBuilder.Build(contextMenu, commands, bindings, nodes[0].Children!);

RTCommandSurfaceBuilder.Build(toolBar, commands, bindings, new[] {
    RTCommandSurfaceNode.Command("document.save"),
    RTCommandSurfaceNode.Separator(),
    RTCommandSurfaceNode.Menu("More",
        RTCommandSurfaceNode.Command("document.export"))
});
```

Use `RTCommandSurfaceNode.Command(id, "Custom text")` when one surface needs a fixed caption instead of the command's dynamic caption.

The builder does not own the registry or binding manager. Dispose the `RTCommandBindingManager` with the host form.