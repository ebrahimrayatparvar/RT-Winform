# چیدمان و سفارشی‌سازی Ribbon

![نمای مفهومی](../images/RTRibbonLayout.svg)

Page، Group و Commandهای Ribbon با ID ثابت تعریف می‌شوند. Action و شرط Enabled در `RTCommandRegistry` باقی می‌ماند و Layout فقط ساختار نمایشی را نگه می‌دارد. کاربران می‌توانند Commandها را Hide/Show کنند و حالت Collapsed را ذخیره کنند. Layout به JSON قابل ذخیره و بازیابی است.
