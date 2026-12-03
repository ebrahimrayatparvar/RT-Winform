# RTComboBox

![نمای مفهومی](../images/RTComboBox.svg)

ComboBox با رسم اختصاصی Itemها، رنگ‌های Theme، حالت Hover/Disabled و پشتیبانی RTL، در حالی که DataBinding بومی WinForms حفظ می‌شود.

ویژگی `Searchable` برای Comboهای قابل تایپ، جست‌وجوی Suggest/Append روی Itemها را فعال می‌کند و `ClearOnEscape` انتخاب فعلی را با Escape پاک می‌کند.

```csharp
var combo = new RTComboBox {
    DropDownStyle = ComboBoxStyle.DropDown,
    Searchable = true
};
```

برای Popup جست‌وجوی کاملاً اختصاصی RT از `RTComboEdit` استفاده کنید.
