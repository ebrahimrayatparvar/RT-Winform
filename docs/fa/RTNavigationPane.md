# RTNavigationPane

![نمای مفهومی](../images/RTNavigationPane.svg)

کانتینر ناوبری برنامه با منوی عمودی Theme و یک صفحه فعال. هر صفحه Key ثابت، Caption و SVG Icon اختیاری دارد. آیکن‌ها هنگام تغییر Theme دوباره با رنگ جدید رندر می‌شوند.

```csharp
pane.AddPage("dashboard", "داشبورد", dashboardControl, icon);
pane.SelectPage("dashboard");
pane.Collapsed = true;
```

در حالت Collapsed منو جمع می‌شود و متن‌ها به Initial کوتاه تبدیل می‌شوند.
