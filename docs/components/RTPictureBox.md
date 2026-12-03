# RTPictureBox

![Concept preview](../images/RTPictureBox.svg)

Theme-aware image surface with native PictureBox sizing modes plus RT chrome. Use `CornerRadius` for rounded clipping and `BorderThickness` / `BorderColor` for a themed frame.

```csharp
var avatar = new RTPictureBox {
    Image = image,
    SizeMode = PictureBoxSizeMode.Zoom,
    CornerRadius = 18,
    BorderThickness = 1
};
```

The control updates its clipping region when resized and disposes temporary GDI regions used by the chrome. The caller still owns images assigned through the inherited `Image` property.
