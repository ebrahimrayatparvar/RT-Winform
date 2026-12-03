# RTDocumentManager

![نمای مفهومی](../images/RTDocumentManager.svg)

محیط مدیریت سند تب‌دار با Key یکتا است و اجازه نمی‌دهد یک سند با یک Key چند بار باز شود.

## API مدیریت Workspace

- `Open`، `Activate` و `Rename`
- `Contains` و `TryGetContent`
- `Close` و `CloseActive`
- `CloseAll`
- `CloseOthers`
- `CloseToRight`
- `SelectNext` و `SelectPrevious`
- `ActiveKey`، `ActiveContent` و `DocumentCount`

میانبرها:

- `Ctrl+W` یا `Ctrl+F4`: بستن سند فعال
- `Ctrl+Tab`: رفتن به سند بعدی
- `Ctrl+Shift+Tab`: رفتن به سند قبلی
- کلیک وسط روی Tab: بستن همان سند

```csharp
documents.Open("orders", "Orders", () => new OrdersView());

documents.DocumentClosing += (_, e) =>
{
    if (HasUnsavedChanges(e.Content))
        e.Cancel = true;
};

documents.CloseOthers("orders");
documents.CloseToRight("orders");
```

اگر `DisposeContentOnClose` فعال باشد، Content سند هنگام بسته‌شدن Dispose می‌شود.

تصویر بالا نمای مفهومی مستندات است.
