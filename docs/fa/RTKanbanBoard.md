# RTKanbanBoard

![نمای مفهومی](../images/RTKanbanBoard.svg)

برد Kanban با رسم اختصاصی، ستون و Card نوع‌دار، WIP Limit، فیلتر، Progress، انتخاب، صفحه‌کلید و Drag بین ستون‌ها.

```csharp
kanban.SetBoard(columns, items);
kanban.ItemMoving += (_, e) => {
    if (!CanMove(e.Item, e.TargetColumnKey))
        e.Cancel = true;
};
```

WIP Limit بر اساس تمام Cardهای ستون محاسبه می‌شود و Filter روی آن اثر نمی‌گذارد. در RTL ترتیب ستون‌ها Mirror می‌شود. قبل از جابه‌جایی رویداد قابل لغو `ItemMoving` و پس از موفقیت `ItemMoved` اجرا می‌شود.
