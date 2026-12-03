# ستون محاسباتی و Selection پایدار Grid

![نمای مفهومی](../images/RTComputedGridSource.svg)

`RTComputedGridSource` ستون‌های Unbound/محاسباتی را بدون کپی‌کردن ردیف‌ها و به‌صورت On-demand اضافه می‌کند و Cache آن بر اساس Row یا Column قابل invalidate است.

`RTSelectableGridSource` انتخاب ردیف‌ها را جدا از Data نگه می‌دارد. با Identity پایدار مثل ID رکورد، انتخاب‌ها به شماره ردیف وابسته نیستند. `RTGridSelectionController` ستون Checkbox و Select All/Clear روی Header را آماده می‌کند.
