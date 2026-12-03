# RTTimelineControl

![Concept illustration](../images/RTTimelineControl.svg)

Scrollable owner-drawn timeline for audit history, business events, activity feeds and milestones. Items use stable keys and typed Gregorian `DateTime`; labels follow the global RT display calendar.

```csharp
timeline.SetItems(new[] {
    new RTTimelineItem("created", createdAt, "Request created"),
    new RTTimelineItem("paid", paidAt, "Payment received", Accent: Color.SeaGreen)
});
timeline.Orientation = RTTimelineOrientation.Vertical;
timeline.ItemActivated += (_, e) => OpenHistory(e.Item.Key);
```

Features include vertical/horizontal layouts, newest-first ordering, text filtering, selection, mouse activation, keyboard navigation, RTL mirroring and themed accent colors.
