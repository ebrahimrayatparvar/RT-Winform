# RTLookupEdit
Searchable modal lookup with unique typed keys, captions and ValueChanged. SetItems replaces the list. Search is local and synchronous; remote paging and custom popup rendering are pending.
```csharp
lookup.SetItems(new[] { new RTLookupItem(1, "Active"), new RTLookupItem(2, "Inactive") });
lookup.Value = 1;
```