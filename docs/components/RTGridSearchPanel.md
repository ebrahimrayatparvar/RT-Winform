# RTGridSearchPanel

Interactive search and navigation panel for `RTGridControl`.

Attach it to a grid and it searches the virtual source rows while respecting visible columns.

## Features

- Previous / Next navigation
- automatic scrolling to the matching cell
- search across all visible columns or only the active column
- case-sensitive search with `MatchCase`
- whole-word search with `WholeWord`
- optional wrapping with `WrapSearch`
- `Enter` for next match
- `Shift+Enter` for previous match
- `Escape` to clear the query
- localized buttons and placeholder
- current match / total match status
- programmatic `FindNext()`, `FindPrevious()` and `ClearSearch()`

```csharp
var search = new RTGridSearchPanel
{
    Dock = DockStyle.Top,
    SearchAllColumns = true,
    MatchCase = false,
    WholeWord = false,
    WrapSearch = true
};

search.Attach(grid);
search.Query = "Tehran";
```

Set `SearchAllColumns = false` when the panel should search only the currently active grid column.
