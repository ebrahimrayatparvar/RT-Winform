# Binding خودکار Model به Grid

![نمای مفهومی](../images/RTObjectGridSource.svg)

با `RTObjectGridSchema<T>` دیگر برای Gridهای معمولی لازم نیست Column و Selectorها را دستی تعریف کنید. Schema از `TypeDescriptor` ساخته می‌شود و Attributeهای استاندارد `Browsable` و `DisplayName` را رعایت می‌کند.

Attribute اختصاصی `RTGridField` نیز Caption، Order، Width، Format و Visible را تنظیم می‌کند. برای سناریوهای فیلتر/مرتب‌سازی پیشرفته، `BindQueryableObjects` یک `RTMemoryGridSource<T>` آماده می‌کند.
