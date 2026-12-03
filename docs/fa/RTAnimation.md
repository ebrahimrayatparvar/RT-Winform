# RTAnimation

Scheduler مشترک در هر UI Thread اکنون تمام Animationهای فعال را با یک Timer مدیریت می‌کند. هر RTAnimation بر اساس Elapsed Time و Easing مکعبی اجرا و پس از پایان از Scheduler حذف می‌شود.
