# RTGridControl

![نمای مفهومی](../images/RTGridControl.svg)

پایه Virtual Mode گرید با ظاهر Theme. `RTGridColumn` از Width، MinimumWidth، Visible، Frozen، ReadOnly، Resizable، Format، NullValue، Tooltip و Alignment متن و Header پشتیبانی می‌کند.

ظاهر گرید اکنون بر اساس Density ارتفاع Header و Row را تنظیم می‌کند و دارای ردیف‌های یکی‌درمیان، GridLine افقی مدرن، Padding سلول، Selection با Accent و Header پررنگ است. ویژگی‌های `AlternatingRows`، `ModernGridLines`، `RowHeight` و `HeaderHeight` قابل تنظیم هستند.

برای مدیریت کامل ستون‌ها:

```csharp
grid.ShowColumnManager(this);
```

[راهنمای Column Manager](RTGridColumnManager.md)
