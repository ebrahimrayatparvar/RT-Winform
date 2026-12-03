# RTKanbanBoard

![Concept illustration](../images/RTKanbanBoard.svg)

Owner-drawn Kanban board with typed columns and cards, WIP limits, filtering, progress, selection, keyboard navigation and drag/move operations.

```csharp
kanban.SetBoard(
    new[] {
        new RTKanbanColumn("todo", "Backlog", 5),
        new RTKanbanColumn("doing", "In progress", 3, Color.MediumPurple),
        new RTKanbanColumn("done", "Done", 0, Color.SeaGreen)
    },
    new[] {
        new RTKanbanItem("grid", "doing", "Grid polishing",
            "Column manager + styles", 70)
    });

kanban.ItemMoving += (_, e) => {
    if (!CanMove(e.Item, e.TargetColumnKey))
        e.Cancel = true;
};
```

WIP limits are enforced against all cards in a column, independent of the current text filter. RTL mirrors column order. Arrow keys move selection; Enter/Space activate a card. Dragging a card between columns raises cancellable `ItemMoving` and then `ItemMoved`.
