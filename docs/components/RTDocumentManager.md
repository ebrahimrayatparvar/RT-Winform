# RTDocumentManager

![Concept illustration](../images/RTDocumentManager.svg)

Tabbed document workspace with keyed single-instance documents, activation, rename, cancellable closing, Ctrl+W and Ctrl+Tab navigation. Middle-click closes a tab when close behavior is enabled.

```csharp
documents.Open("orders", "Orders", () => new OrdersView());
documents.DocumentClosing += (_, e) => {
    if (HasUnsavedChanges(e.Content)) e.Cancel = true;
};
```

Set `DisposeContentOnClose` when the manager should own and dispose document content.
