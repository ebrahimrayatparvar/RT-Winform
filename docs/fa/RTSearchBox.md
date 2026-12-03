# RTSearchBox

![نمای مفهومی](../images/RTSearchBox.svg)

جست‌وجوی Debounceدار با Enter، Escape و دکمه پاک‌کردن.

- `SearchRequested`: هم بعد از پایان Debounce و هم با Enter اجرا می‌شود.
- `SearchSubmitted`: فقط وقتی کاربر Enter بزند اجرا می‌شود.
- `QueryChanged`: بلافاصله با تغییر متن اجرا می‌شود.
- `DebounceMilliseconds`: زمان تأخیر جست‌وجوی خودکار را تعیین می‌کند.
- Escape متن جست‌وجو را پاک می‌کند.

```csharp
var search = new RTSearchBox
{
    DebounceMilliseconds = 350,
    PlaceholderText = "جست‌وجو..."
};

search.SearchRequested += (_, e) => RefreshResults(e.Query);
search.SearchSubmitted += (_, e) => OpenFirstResult(e.Query);
```

تصویر بالا نمای مفهومی مستندات است.
