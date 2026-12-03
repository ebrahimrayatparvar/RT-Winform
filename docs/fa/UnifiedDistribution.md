# معماری خروجی یکپارچه RT WinForms

هدف این معماری این است که برنامه‌نویس مصرف‌کننده فقط **یک Reference یا یک NuGet Package** اضافه کند و تمام کامپوننت‌های RT WinForms را در اختیار داشته باشد.

## تجربه مصرف‌کننده

در زمان توسعه فقط پروژه اصلی Reference می‌شود:

```xml
<ProjectReference Include="../RT.WinForms/RT.WinForms.csproj" />
```

بعد از انتشار NuGet نیز فقط یک پکیج نصب می‌شود:

```bash
dotnet add package RT.WinForms
```

با همین یک ورودی، ماژول‌های Core، Controls، Grid، TreeList، Pivot، Export، Charts، Navigation، Printing، Scheduler، Spreadsheet و Design در دسترس هستند.

## یک پکیج، چند اسمبلی داخلی

منظور از خروجی یکپارچه این نیست که تمام سورس پروژه را به اجبار داخل یک DLL بسیار بزرگ قرار دهیم.

خروجی عمومی ما **یک NuGet Package** با نام `RT.WinForms` است، اما داخل آن DLLهای ماژول‌های داخلی قرار می‌گیرند. مصرف‌کننده هیچ‌کدام از ماژول‌ها را جداگانه نصب یا مدیریت نمی‌کند.

پروژه:

`src/RT.WinForms/RT.WinForms.csproj`

همه ماژول‌ها را ProjectReference می‌کند و هنگام Pack، DLLها و فایل‌های XML Documentation تمام ماژول‌ها را داخل همان `RT.WinForms.nupkg` قرار می‌دهد.

در نتیجه:

- برای مصرف‌کننده: یک Package/Reference
- برای توسعه‌دهنده کتابخانه: معماری ماژولار
- برای نگهداری: وابستگی و Coupling کمتر
- برای آینده Designer: امکان جداسازی بخش‌های Design-time
- برای انتشار: فقط یک Artifact عمومی

## ساختار Solution

خود پروژه `RT.WinForms` و تمام ماژول‌های Runtime از جمله Scheduler و Spreadsheet در Solution اصلی قرار دارند تا Build از مسیر واحد انجام شود.

## ساخت و خروجی گرفتن

برای Build مستقیم ورودی یکپارچه:

```bash
dotnet build src/RT.WinForms/RT.WinForms.csproj -c Release -f net8.0-windows
```

برای ساخت Package نهایی:

```powershell
.\scripts\pack.ps1
```

اسکریپت Pack فقط همین پروژه را Pack می‌کند:

```text
src/RT.WinForms/RT.WinForms.csproj
```

و خروجی عمومی در مسیر زیر ساخته می‌شود:

```text
artifacts/packages/RT.WinForms.<version>.nupkg
```

بنابراین دیگر قرار نیست برای Core، Grid، Charts، Scheduler و سایر ماژول‌ها جداگانه Package بگیریم.

## چرا یک DLL غول‌پیکر نمی‌سازیم؟

یک DLL بزرگ باعث Coupling بیشتر، Build کندتر، نگهداری سخت‌تر و پیچیده شدن بخش Designer می‌شود.

الگوی مناسب برای یک کتابخانه UI بزرگ این است که **مرزهای داخلی ماژولار بمانند اما نقطه ورود و نصب برای مصرف‌کننده واحد باشد**.

RT WinForms از همین الگو استفاده می‌کند.
