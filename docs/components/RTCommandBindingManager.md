# RTCommandBindingManager

One command definition can drive multiple UI surfaces without duplicating click handlers or state logic.

`RTCommand` supports:

- stable Id, caption, category and execute action
- shortcut
- dynamic enabled predicate
- dynamic checked predicate
- optional dynamic caption
- search keywords for the command palette

```csharp
var commands = new RTCommandRegistry();
commands.Register(new RTCommand(
    "document.save",
    "Save",
    "Document",
    Save,
    Keys.Control | Keys.S,
    IsEnabled: () => document.IsDirty,
    IsChecked: null,
    DynamicCaption: () => document.IsDirty ? "Save *" : "Save"));

using var bindings = new RTCommandBindingManager();
bindings.Bind(saveButton, commands, "document.save");
bindings.Bind(saveMenuItem, commands, "document.save");
bindings.Bind(saveToolButton, commands, "document.save");
bindings.AttachShortcuts(this, commands);
```

Bindings synchronize Text, Enabled and checked state. ToolStrip menu items also receive the command shortcut. The manager refreshes lightweight state predicates on application idle by default; set `AutoRefreshOnIdle=false` and call `Refresh()` explicitly for hosts that prefer manual invalidation.

Dispose the manager with its form to detach handlers.
