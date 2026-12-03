# RTCardPanel
Double-buffered card container with CornerRadius, ShadowDepth and GradientEnd. Child controls retain rectangular layout; use padding to keep children inside the painted card. Shadow is drawn inside the control bounds.
```csharp
var card = new RTCardPanel { CornerRadius = 16, ShadowDepth = 5, GradientEnd = Color.AliceBlue };
```