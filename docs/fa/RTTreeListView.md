# RTTreeListView

![نمای مفهومی](../images/RTTreeListView.svg)

یک View کامل روی TreeList شامل جست‌وجوی چندستونی Debounceدار، حفظ والدین هنگام فیلتر، Expand/Collapse All، تعداد Nodeهای قابل‌مشاهده و نمایش مسیر Node انتخاب‌شده است.

برای Treeهای Lazy، متد `ExpandAllAsync` با Cancellation و سقف تعداد Node از بارگذاری بدون محدودیت جلوگیری می‌کند.
