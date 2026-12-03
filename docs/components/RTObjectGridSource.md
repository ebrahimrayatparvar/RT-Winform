# Automatic object binding

![Concept illustration](../images/RTObjectGridSource.svg)

`RTObjectGridSchema<T>` builds a typed grid schema from `TypeDescriptor`, honoring standard `Browsable` and `DisplayName` metadata. `RTGridFieldAttribute` adds optional RT-specific Caption, Order, Width, Format and Visible settings.

```csharp
public sealed class OrderRow
{
    [RTGridField(Order = 0, Width = 70)]
    public int Id { get; init; }

    [DisplayName("Customer")]
    [RTGridField(Order = 1, Width = 220)]
    public string Name { get; init; } = "";

    [RTGridField(Order = 2, Format = "N2")]
    public decimal Total { get; init; }
}

var source = grid.BindObjects(orders);
```

Use `BindQueryableObjects` when you also need `RTMemoryGridSource<T>` filtering, sorting, grouping and summaries. Explicit schemas can include/exclude properties without changing the model type.
