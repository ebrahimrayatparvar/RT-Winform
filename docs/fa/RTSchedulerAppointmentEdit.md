# RTSchedulerAppointmentEdit

![نمای مفهومی](../images/RTSchedulerAppointmentEdit.svg)

ویرایشگر کامل Appointment شامل عنوان، شروع، پایان، Location، Resource، Accent و Recurrence.

`RTSchedulerAppointmentDialog.TryEdit` همین کنترل را در یک Dialog آماده با اعتبارسنجی نمایش می‌دهد.

Start/End از `RTDateTimeEdit` استفاده می‌کنند و با وجود نمایش شمسی یا میلادی، مقدار داخلی همچنان `DateTime` میلادی است.
