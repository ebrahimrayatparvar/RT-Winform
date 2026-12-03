# RTGanttControl

![نمای مفهومی](../images/RTGanttControl.svg)

کنترل Gantt سلسله‌مراتبی برای برنامه‌ریزی پروژه. هر Task دارای Key ثابت، Start/End از نوع `DateTime` میلادی، درصد پیشرفت، Parent اختیاری، رنگ و Tag است. Dependency بین Taskهای پیش‌نیاز و بعدی رسم می‌شود.

```csharp
gantt.SetTasks(tasks, dependencies);
gantt.Scale = RTGanttScale.Week;
```

Expand/Collapse، تشخیص Cycle، انتخاب Task، Progress، Dependency، مقیاس Day/Week/Month، Scroll و کنترل کیبوردی پشتیبانی می‌شوند. تاریخ‌های روی Timeline می‌توانند شمسی نمایش داده شوند ولی داده داخلی تغییر نمی‌کند.
