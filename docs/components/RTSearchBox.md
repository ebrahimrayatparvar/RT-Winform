# RTSearchBox

![Concept illustration](../images/RTSearchBox.svg)

Debounced search box with Enter/Escape behavior, a clear action, and separate events for live/debounced search versus explicit submit.

- `SearchRequested`: raised by the debounce timer and by Enter.
- `SearchSubmitted`: raised only when the user explicitly presses Enter.
- `QueryChanged`: raised immediately when the text changes.
- `DebounceMilliseconds`: controls delayed search execution.
- Escape clears the query.

```csharp
var search = new RTSearchBox
{
    DebounceMilliseconds = 350,
    PlaceholderText = "Search..."
};

search.SearchRequested += (_, e) => RefreshResults(e.Query);
search.SearchSubmitted += (_, e) => OpenFirstResult(e.Query);
```
