# RTPivotGrid

![نمای مفهومی](../images/RTPivotGrid.svg)

PivotGrid از چند Measure، Totals و Grand Total پشتیبانی می‌کند و اکنون Drill-down نیز دارد. با DoubleClick روی سلول، رویداد DrillDownRequested رکوردهای اصلی مربوط به همان Row/Column را برمی‌گرداند. متد DrillDown نیز مستقیم قابل استفاده است.


در `BindMulti` هر Measure می‌تواند Aggregate مستقل داشته باشد؛ برای نمونه Revenue با Sum، تعداد سفارش با Count و میانگین مبلغ با Average همزمان در یک Pivot قابل نمایش هستند.
