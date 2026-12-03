# ذخیره Async و Concurrency در Editable Grid

![نمای مفهومی](../images/RTAsyncGridCommit.svg)

`RTAsyncGridCommitCoordinator` بدون وابسته‌کردن Grid به SQL یا API، وضعیت‌های Pending، Saving، Saved، Error و Conflict را مدیریت می‌کند.

اگر کاربر یک Cell را قبل از پایان Save قبلی دوباره تغییر دهد، پاسخ قدیمی با Generation Counter نادیده گرفته می‌شود. تعداد Commitهای همزمان نیز محدود است. برنامه میزبان Callback ذخیره و منطق Concurrency Token/Transaction را تعیین می‌کند.
