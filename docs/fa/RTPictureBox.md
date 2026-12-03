# RTPictureBox

![نمای مفهومی](../images/RTPictureBox.svg)

نمایش تصویر با قابلیت‌های استاندارد PictureBox به‌همراه قاب RT. با `CornerRadius` تصویر به‌صورت گردگوشه Clip می‌شود و `BorderThickness` و `BorderColor` قاب را کنترل می‌کنند.

```csharp
var picture = new RTPictureBox {
    Image = image,
    CornerRadius = 16,
    BorderThickness = 1
};
```

مالکیت Image اصلی همچنان با کد برنامه است. تصویر مستندات نمای مفهومی است.
