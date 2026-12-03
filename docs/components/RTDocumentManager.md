# RTDocumentManager

![Concept illustration](../images/RTDocumentManager.svg)

Tabbed document workspace with keyed single-instance documents, activation, rename, cancellable closing and keyboard navigation.

## Workspace API

- `Open` / `Activate` / `Rename`
- `Contains` / `TryGetContent`
- `Close` / `CloseActive`
- `CloseAll`
- `CloseOthers`
- `CloseToRight`
- `SelectNext` / `SelectPrevious`
- `ActiveKey`, `ActiveContent`, `DocumentCount`

Keyboard shortcuts:

- `Ctrl+W` or `Ctrl+F4`: close active document
- `Ctrl+Tab`: next document
- `Ctrl+Shift+Tab`: previous document
- middle-click: close a tab when close behavior is enabled

```csharp
documents.Open("orders", "Orders", () => new OrdersView());

documents.DocumentClosing += (_, e) =>
{
    if (HasUnsavedChanges(e.Content))
        e.Cancel = true;
};

// Workspace commands
documents.CloseOthers("orders");
documents.CloseToRight("orders");
```

Set `DisposeContentOnClose` when the manager should own and dispose document content.
