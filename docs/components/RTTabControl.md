# RTTabControl

![Concept preview](../images/RTTabControl.svg)

Owner-drawn themed tabs with accent selection. Optional document-style behavior is available through:

- `ShowCloseButtons`
- cancellable `TabClosing`
- `AllowTabReorder` drag/drop
- `TabsReordered`
- configurable `TabWidth` and `TabHeight`

```csharp
var tabs = new RTTabControl {
    Dock = DockStyle.Fill,
    ShowCloseButtons = true,
    AllowTabReorder = true
};
tabs.TabClosing += (_, e) => {
    if (HasUnsavedChanges(e.Page)) e.Cancel = true;
};
```

Closing a tab disposes its TabPage after `TabClosing` accepts the operation.
