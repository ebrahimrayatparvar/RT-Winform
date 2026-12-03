# Design Host خارج از Process

پروژه `RT.WinForms.DesignHost` یک برنامه مستقل ویندوزی است که RTDesignCatalog را جستجو می‌کند و کامپوننت انتخاب‌شده را در یک Preview Surface جدا از IDE می‌سازد. نام کامپوننت را می‌توان از Command Line نیز ارسال کرد.

این Host پایه مناسبی برای ابزار مستندسازی و اتصال بعدی به Designer ویژوال استودیو است، اما VSIX یا جایگزین پروتکل رسمی WinForms Designer مایکروسافت نیست.
