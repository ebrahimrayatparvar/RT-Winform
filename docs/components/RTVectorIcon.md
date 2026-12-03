# RTVectorIcon and RTSvgPictureBox
Restricted monochrome SVG renderer for locally supplied icons. Supports rect, circle, ellipse, line, polygon, polyline, and M/L/H/V/C/Q/Z absolute and relative path commands. XML DTDs and external resources are prohibited. No CSS, gradients, transforms, groups, arcs, or full SVG styling; unsupported elements throw. Draw or Render with an explicit fill or stroke; caller owns returned bitmap and parsed icon. RTSvgPictureBox owns its parsed icon and uses current theme foreground.
```csharp
var icon = new RTSvgPictureBox { Svg = "<svg viewBox='0 0 24 24'><path d='M4 12 L9 17 L20 6'/></svg>" };
```
For button images, create a bitmap with Render and dispose it after the button no longer uses it.