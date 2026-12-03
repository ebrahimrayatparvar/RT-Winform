# RTTabControl

![نمای مفهومی](../images/RTTabControl.svg)

TabControl با رسم اختصاصی Theme و خط Accent برای تب انتخاب‌شده. حالت مدیریت سند نیز اضافه شده است:

- نمایش دکمه بستن با `ShowCloseButtons`
- رویداد قابل لغو `TabClosing`
- جابه‌جایی تب با Drag & Drop از طریق `AllowTabReorder`
- رویداد `TabsReordered`
- تنظیم عرض و ارتفاع تب

```csharp
var tabs = new RTTabControl {
    ShowCloseButtons = true,
    AllowTabReorder = true
};
```

پس از تأیید رویداد TabClosing، TabPage بسته و Dispose می‌شود.
