# RTGroupPanel

![نمای مفهومی](../images/RTGroupPanel.svg)

کانتینر گروهی OwnerDraw با Border و Radius هماهنگ Theme و عنوان RTL.

با `Collapsible=true` می‌توان بخش تنظیمات را باز و بسته کرد. متدهای `Collapse()`، `Expand()` و `ToggleCollapsed()` و رویداد `CollapsedChanged` وجود دارند. وضعیت Visible کنترل‌های فرزند هنگام Collapse ذخیره و هنگام Expand بازیابی می‌شود.

```csharp
var group = new RTGroupPanel {
    Text = "تنظیمات پیشرفته",
    Collapsible = true,
    Dock = DockStyle.Top
};
```
