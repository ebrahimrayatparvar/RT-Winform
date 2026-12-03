# میزبان مستقل Design

`RT.WinForms.DesignHost` اکنون تمام کنترل‌های عمومی RT را به‌صورت خودکار پیدا می‌کند، بر اساس Category فیلتر می‌کند و برای هر کنترل داده نمونه مناسب می‌سازد.

برای اجرای تعاملی:

```powershell
dotnet run --project src/RT.WinForms.DesignHost -f net10.0-windows -- RTNumericEdit
```

برای تولید تصویر واقعی از اجرای یک کنترل:

```powershell
dotnet run --project src/RT.WinForms.DesignHost -f net10.0-windows -- --render RTGridControl --output artifacts/grid.png --skin ModernDark
```

و برای تولید تصویر تمام کنترل‌ها:

```powershell
.\scripts\render-docs.ps1 -Skin ModernLight
```

SVGهای داخل `docs/images` تصاویر مفهومی هستند؛ خروجی `docs/screenshots` اسکرین‌شات واقعی Runtime خواهد بود. این تفکیک باعث می‌شود در مستندات مشخص باشد کدام تصویر طراحی مرجع و کدام تصویر اجرای واقعی است.