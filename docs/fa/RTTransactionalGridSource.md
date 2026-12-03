# RTTransactionalGridSource

![نمای مفهومی](../images/RTTransactionalGrid.svg)

این Wrapper روی هر `IRTEditableGridSource` تاریخچه تغییرات، Undo/Redo، لیست Pending Changes، AcceptChanges و RejectChanges ایجاد می‌کند. در `RTEditableGridControl` کلیدهای Ctrl+Z و Ctrl+Y به‌صورت خودکار فعال می‌شوند.

تراکنش پایگاه داده و Concurrency همچنان وظیفه لایه Repository برنامه است و Grid فقط تغییرات سمت UI را مدیریت می‌کند.
