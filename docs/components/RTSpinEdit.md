# RTSpinEdit

![Concept preview](../images/RTSpinEdit.svg)

Lightweight themed native `NumericUpDown` with decimal Value, Minimum, Maximum, Increment and DecimalPlaces, plus RT interaction helpers:

- select-all on focus and Ctrl+A
- optional MouseWheel value changes
- configurable wheel step multiplier
- optional Ctrl-accelerated wheel changes
- Escape clears the text selection without changing the committed value

```csharp
var price = new RTSpinEdit {
    Minimum = 0,
    Maximum = 1_000_000,
    DecimalPlaces = 2,
    Increment = 0.25m,
    MouseWheelSteps = 2,
    AccelerateWithControl = true
};
```

For fully RT-owned rounded chrome, prefix/suffix presentation and richer numeric UX use [RTNumericEdit](RTNumericEdit.md).
