# RTGanttControl

![Concept illustration](../images/RTGanttControl.svg)

Hierarchical Gantt timeline for project planning. Tasks use stable string keys, typed Gregorian `DateTime` Start/End values, progress 0–100, optional parent keys, colors and tags. Dependencies connect predecessor and successor task bars.

```csharp
gantt.SetTasks(
    new[] {
        new RTGanttTask("release","Release 1.0",start,end,35),
        new RTGanttTask("backend","Backend",start,end.AddDays(-4),70,"release"),
        new RTGanttTask("ui","UI polish",start.AddDays(3),end,45,"release")
    },
    new[] { new RTGanttDependency("backend","ui") });

gantt.Scale = RTGanttScale.Week;
gantt.CollapseAll();
```

Features include hierarchy validation, hierarchy and dependency cycle detection, expand/collapse, task selection and activation, dependency connectors, progress overlays, Day/Week/Month time scales, scrolling and keyboard navigation. `TaskChanging` is cancellable; `UpdateTask`, `ShiftTask`, `ResizeTask` and `SetProgress` update tasks while preserving hierarchy state. Ctrl+Left/Right shifts the selected task by one day and numpad +/- changes progress by 5%.

Date labels follow the global RT display calendar while task data remains Gregorian.
