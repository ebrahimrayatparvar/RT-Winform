# معماری خروجی یکپارچه RT WinForms

هدف این معماری این است که برنامه‌نویس مصرف‌کننده فقط **یک Reference یا یک NuGet Package** اضافه کند و تمام کامپوننت‌های RT WinForms را در اختیار داشته باشد.

## استفاده در زمان توسعه

در حالت Project Reference فقط این پروژه اضافه می‌شود:

```xml
<ProjectReference Include="../RT.WinForms/RT.WinForms.csproj" />
```

بعد از انتشار NuGet نیز فقط یک پکیج نصب می‌شود:

```bash
dotnet add package RT.WinForms
```

با همین یک ورودی، ماژول‌های Core، Controls، Grid، TreeList، Pivot، Export، Charts، Navigation، Printing، Scheduler، Spreadsheet و Design در دسترس خواهند بود.

## چرا داخل پروژه ماژول‌ها جدا می‌مانند؟

اگر تمام سورس‌ها را در یک پروژه و یک DLL بسیار بزرگ ادغام کنیم، وابستگی بین بخش‌ها زیاد می‌شود، توسعه و Build افزایشی کندتر می‌شود و نگهداری Designer و ماژول‌های سنگین سخت‌تر خواهد شد.

بنابراین ساختار داخلی ماژولار می‌ماند، ولی پروژه‌ی:

`src/RT.WinForms/RT.WinForms.csproj`

به‌عنوان پروژه‌ی Umbrella همه‌ی ماژول‌ها را Reference می‌کند.

مصرف‌کننده فقط همین پروژه را Reference می‌کند. در زمان Pack نیز DLLهای ماژول‌ها داخل یک پکیج واحد `RT.WinForms` قرار می‌گیرند.

## خروجی

```bash
dotnet build src/RT.WinForms/RT.WinForms.csproj -c Release -f net8.0-windows
dotnet pack src/RT.WinForms/RT.WinForms.csproj -c Release
```

یعنی از دید مصرف‌کننده یک محصول و یک پکیج داریم، ولی از دید توسعه‌ی داخلی معماری تمیز و ماژولار حفظ می‌شود.

این همان مدلی است که برای یک کتابخانه‌ی بزرگ UI حرفه‌ای مناسب‌تر از یک DLL غول‌پیکر است.
