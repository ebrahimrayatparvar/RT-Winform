# RTTreeList

![نمای مفهومی](../images/RTTreeList.svg)

TreeList اکنون API کامل Hierarchy را دارد: Lazy Load غیرهمزمان با Cancellation، Filter با حفظ والدین، CheckBox سه‌حالته، Icon برای Node، ویرایش Inline ستون درخت، جابه‌جایی Node با جلوگیری از Cycle، Drag & Drop، Summary و ذخیره Layout.

```csharp
var tree = new RTTreeList {
    ShowCheckBoxes = true,
    AllowNodeEditing = true
};

tree.SetLazyNodesAsync(
    roots, columns, "Name",
    node => node.Values["HasChildren"] is true,
    async (node, ct) => await repository.LoadChildren(node.Key, ct));
```

`ExpandAllAsync` هم Cancellation دارد و هم سقف تعداد Node برای جلوگیری از بارگذاری نامحدود. خطای Loader از رویداد `NodeLoadFailed` و از طریق `e.Exception` اعلام می‌شود.

CheckState به فرزندان Cascade می‌شود و وضعیت والد بر اساس فرزندان به Checked/Unchecked/Indeterminate تغییر می‌کند.

`CaptureLayout` و `RestoreLayout` تنظیم ستون‌ها، Nodeهای باز، CheckState، Node انتخاب‌شده، Filter متنی، Indent و نمایش CheckBox را ذخیره می‌کنند.

Imageهایی که با `SetNodeIcon` داده می‌شوند توسط برنامه میزبان مدیریت و Dispose می‌شوند.
