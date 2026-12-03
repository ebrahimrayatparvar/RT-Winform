# طراح چندبعدی Pivot

![نمای مفهومی](../images/RTPivotDesignerMulti.svg)

طراح Pivot اکنون امکان انتخاب چند فیلد برای محور سطر، چند فیلد برای محور ستون و چند Measure عددی را دارد. محاسبات سفارشی، Grand Total، جابه‌جایی محورهای Row/Column و ذخیره و بازیابی Layout به JSON نیز اضافه شده‌اند. تصویر بالا نمای مفهومی است.


## فیلتر نوع‌دار

Designer از `RTFilter` روی تمام Fieldهای تعریف‌شده پشتیبانی می‌کند. مقدار فیلتر با نوع واقعی Field نگهداری می‌شود و قبل از ساخت Matrix روی داده اصلی اعمال می‌شود.

Filterها در JSON Layout ذخیره می‌شوند و با `RestoreLayout` دوباره برمی‌گردند. دکمه Filters رابط آماده `RTPivotFilterDialog` را باز می‌کند و `FilteredRowCount` تعداد رکوردهای باقی‌مانده را نشان می‌دهد.
