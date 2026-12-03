# Companion اختیاری Visual Studio Designer

![نمای مفهومی](../images/RTVisualStudioDesigner.svg)

پروژه `RT.WinForms.DesignTools` به‌صورت جدا از Runtime ساخته شده تا وابستگی Designer SDK وارد برنامه نهایی نشود. کنترل‌های اصلی فقط با نام رشته‌ای `RTControlDesigner` به Designer اشاره می‌کنند.

Smart Actionهای اولیه شامل Standard Size، تغییر RTL و Dock Fill هستند. این پروژه برای مدل Out-of-Process Designer دات‌نت طراحی شده و باید برای بررسی واقعی داخل Visual Studio از طریق بسته NuGet مصرف شود، نه صرفاً ProjectReference.
