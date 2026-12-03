# RTVectorIcon and RTSvgPictureBox

![Concept preview](../images/RTVectorIcon.svg)

Safe monochrome SVG renderer for locally supplied icons. XML DTDs, scripts, CSS and external resources are never loaded.

Supported elements: `g`, nested `svg`, `defs`, `symbol`, local `use`, `rect` (including rounded corners), `circle`, `ellipse`, `line`, `polygon`, `polyline`, and `path`. `use` references are restricted to local `#id` definitions; external references remain blocked.

Supported path commands: M/L/H/V/C/S/Q/T/A/Z, absolute and relative. Supported transforms: translate, scale, rotate, matrix, skewX and skewY, including nested groups.

```csharp
using var icon = RTVectorIcon.Parse("""
<svg viewBox="0 0 24 24">
  <g transform="rotate(-10 12 12)">
    <path d="M4 12 L9 17 A9 9 0 0 0 20 6"/>
  </g>
</svg>
""");
using var bitmap = icon.Render(64, Color.RoyalBlue, 1.5f);
```

This renderer intentionally remains monochrome: definitions may contain gradients/styles but color styling is ignored because the caller supplies one final color. Filters, masks, clipping and external images remain outside the icon contract. Use a full SVG library when those document features are required.
