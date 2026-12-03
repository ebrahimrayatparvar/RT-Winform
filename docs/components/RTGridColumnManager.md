# RTGridColumnManager

![Concept illustration](../images/RTGridColumnManager.svg)

Full column options dialog for `RTGridControl`. It edits visibility, display order, frozen state and width in one transaction. At least one column remains visible and frozen columns are normalized to the leading visible region required by WinForms.

```csharp
grid.ShowColumnManager(this);
```

The existing lightweight `ShowColumnChooser` remains available for applications that only need visibility toggles.
