# Validation Provider و Summary

![نمای مفهومی](../images/RTValidationProvider.svg)

Validation اکنون هم Validator همزمان و هم Async Validator با CancellationToken دارد. `RTValidationProvider` خطا را کنار Editor و روی AccessibilityDescription نمایش می‌دهد و برای `RTRoundedTextEdit` حالت Invalid فعال می‌شود.

`RTValidationSummary` خطاها، هشدارها و Infoها را لیست می‌کند و با دوبار کلیک Focus را به فیلد مربوط می‌برد. `RTDataForm` نیز FieldControls و متد اعمال Validation را در اختیار برنامه می‌گذارد.
