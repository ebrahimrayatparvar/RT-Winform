# RTButton

![Concept preview](../images/RTButton.svg)
A Button-derived owner-drawn control retaining native click, keyboard and dialog semantics. Set `Shape`, `CornerRadius` (logical pixels; -1 follows theme), `VisualStyle`, `Image`, `ImageAlign`, `TextAlign` and `TextImageRelation`.

```csharp
var save = new RTButton { Text = "Save", Shape = RTButtonShape.Pill, VisualStyle = RTButtonStyle.Primary };
save.Click += (_, _) => MessageBox.Show("Saved");
```

The visible circle does not yet change the rectangular hit area. SVG, animations, gradients, badges, loading states, full accessibility verification and advanced designer features are pending.