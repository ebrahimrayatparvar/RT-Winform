# RTLabel

![Concept preview](../images/RTLabel.svg)

Theme-aware label with semantic text tones. `Tone` can follow the default text color or use Muted, Accent, Success, Warning, Danger or Info colors from the active theme profile. `TransparentBackground` is useful when labels are placed on cards, custom panels or images.

```csharp
var status = new RTLabel {
    Text = "Connected",
    Tone = RTLabelTone.Success,
    TransparentBackground = true
};
```

The control retains native Label text layout, mnemonic and accessibility behavior while participating in RT theme changes.
