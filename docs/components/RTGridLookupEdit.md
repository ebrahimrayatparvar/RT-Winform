# RTGridLookupEdit

Searchable multi-column popup lookup for local/in-memory data. It complements `RTAsyncLookupEdit`, which remains the preferred control for remote paging.

```csharp
lookup.SetItems(
    new[] {
        new RTGridLookupItem(1, new Dictionary<string,object?> {
            ["Code"] = "C-001", ["Name"] = "Alpha", ["Created"] = DateTime.Today
        })
    },
    new[] {
        new RTGridLookupColumn("Code", "Code", 90),
        new RTGridLookupColumn("Name", "Name", 160),
        new RTGridLookupColumn("Created", "Created", 120)
    });

lookup.DisplayColumn = "Name";
lookup.Value = 1;
```

Search can target all columns or an explicit subset. DateTime/DateOnly values remain typed in the item model and are formatted through the global Gregorian/Persian display calendar only when rendered.
