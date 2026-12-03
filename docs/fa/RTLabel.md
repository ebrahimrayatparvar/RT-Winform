# RTLabel

![نمای مفهومی](../images/RTLabel.svg)

Label هماهنگ با Theme با رنگ‌های معنایی. ویژگی `Tone` می‌تواند Default، Muted، Accent، Success، Warning، Danger یا Info باشد و رنگ را از Palette تم فعال دریافت می‌کند. با `TransparentBackground` می‌توان Label را روی Card و Panelهای سفارشی قرار داد.

```csharp
var status = new RTLabel {
    Text = "متصل",
    Tone = RTLabelTone.Success,
    TransparentBackground = true
};
```

تصویر بالا نمای مفهومی است و اسکرین‌شات اجرای واقعی نیست.
