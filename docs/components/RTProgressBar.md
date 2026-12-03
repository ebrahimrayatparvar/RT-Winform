# RTProgressBar

![Concept preview](../images/RTProgressBar.svg)

Owner-drawn determinate and marquee progress indicator with themed track, accent fill, RTL support, rounded corners and optional percentage text.

The marquee timer now runs only when the control is visible, has a window handle and `Style == RTProgressStyle.Marquee`, avoiding background timer activity for normal determinate progress bars.

```csharp
var progress = new RTProgressBar {
    Value = 65,
    ShowText = true,
    CornerRadius = 8
};
```
