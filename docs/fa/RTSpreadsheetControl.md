# RTSpreadsheetControl و RTWorkbookControl

![نمای مفهومی](../images/RTSpreadsheetControl.svg)

Spreadsheet سبک بدون نیاز به Excel یا Office Runtime.

امکانات شامل سلول قابل ویرایش، Formula Bar، آدرس سلول، مقدارهای عددی/Boolean/DateTime، نمایش شمسی/میلادی تاریخ، Formula، Range، SUM/AVERAGE/MIN/MAX/COUNT/ROUND/ABS/IF، تشخیص Circular Reference، Clipboard و Fill Down/Right است.

```csharp
sheet.SetCell(1, 0, 3m);
sheet.SetCell(1, 1, 12.50m);
sheet.SetCell(1, 2, "=A2*B2");
```

`RTWorkbookControl` چند Sheet قابل بستن و جابه‌جایی، Rename/Remove/Select، ذخیره JSON نوع‌دار و Import/Export CSV دارد.

مقدار تاریخ داخل Workbook همچنان `DateTime` میلادی است و فقط نمایش از تقویم سراسری پیروی می‌کند. Formula بین Sheetهای مختلف فعلاً تفسیر نمی‌شود.


## Undo/Redo و Find/Replace

Ctrl+Z و Ctrl+Y برای Undo/Redo هستند. Paste، Fill و Delete چندسلولی به‌صورت یک Batch در History ذخیره می‌شوند.

`RTSpreadsheetFindPanel` روی Value یا Formula جست‌وجو می‌کند و Replace All دارد.


## قالب‌بندی سلول

`RTSpreadsheetCellStyle` از رنگ متن/پس‌زمینه، Bold، Italic، Underline، Alignment، Wrap و NumberFormat پشتیبانی می‌کند. تغییر Style داخل Undo/Redo قرار می‌گیرد و همراه JSON Workbook ذخیره می‌شود.

`RTSpreadsheetFormatBar` نوار آماده اعمال این تنظیمات روی Selection است.


## اعتبارسنجی داده

`RTSpreadsheetValidation` از عدد صحیح، اعشاری، تاریخ، زمان، طول متن و لیست مقادیر مجاز پشتیبانی می‌کند. Min/Max، AllowBlank و پیام خطا قابل تنظیم هستند و همراه JSON Workbook ذخیره می‌شوند.

`RTSpreadsheetValidationEdit` و Dialog آماده آن از طریق FormatBar در دسترس هستند. برای Validation نوع List هنگام ویرایش AutoComplete فعال می‌شود.


## قالب‌بندی شرطی و ساختار Sheet

Conditional Formatting روی Range به فرم A1:D20 اعمال می‌شود و شرط‌های مقایسه، Between، Contains، StartsWith/EndsWith و Blank را پشتیبانی می‌کند. Ruleها در JSON Workbook ذخیره می‌شوند.

`RTSpreadsheetCommandBar` دکمه‌های Undo/Redo، درج/حذف سطر و ستون و Freeze/Unfreeze را دارد. عملیات ساختاری آدرس Formulaها را نیز جابه‌جا می‌کند و Reference حذف‌شده به `#REF!` تبدیل می‌شود.


## نوار فرمان Workbook

`RTWorkbookCommandBar` عملیات افزودن، تغییر نام و حذف Sheet، ذخیره و بازکردن JSON Workbook و Import/Export CSV را بدون کدنویسی اضافی در اختیار کاربر قرار می‌دهد.


## Reference و توابع Formula

Referenceها می‌توانند نسبی یا مطلق/ترکیبی باشند: `A1`، `$A1`، `A$1` و `$A$1`. در Fill فقط بخش نسبی جابه‌جا می‌شود و متن شبیه A1 داخل رشته‌های نقل‌قول‌شده تغییر نمی‌کند.

توابع منطقی IF/AND/OR/NOT، تاریخ TODAY/NOW/DATE/YEAR/MONTH/DAY و متن CONCAT/LEN/LEFT/RIGHT/MID/UPPER/LOWER/TEXT اضافه شده‌اند.


## ورود و خروج XLSX

`RTXlsxWorkbookSerializer` فایل `.xlsx` را بدون نیاز به Excel، Office Interop یا کتابخانه ثالث می‌خواند و می‌نویسد.

چند Sheet، مقدارهای عددی/متنی/Boolean، DateTime میلادی، Formula، Merge، Named Range، Hyperlink، Note/Comment اکسل، Data Validation و Conditional Formatting منتقل می‌شوند. Noteها با comments.xml + VML استاندارد Excel نوشته می‌شوند. Validationهای Whole/Decimal/Date/Time/TextLength/List و Ruleهای Conditional استاندارد RT نیز رفت‌وبرگشت دارند. JSON بومی RT همچنان برای View State، Protection policy و metadata اختصاصی کامل‌تر است.


## Merge و Protection

سلول‌های انتخاب‌شده با `MergeSelection()` قابل ادغام هستند و Merge Rangeها همراه JSON Workbook ذخیره و در Insert/Delete جابه‌جا می‌شوند.

Style هر سلول دارای `Locked` است. با Protect کردن Sheet، ویرایش سلول‌های Locked در UI متوقف می‌شود و می‌توان اجازه Formatting یا تغییر ساختار را جداگانه فعال کرد.

رمز Protection با Salt و PBKDF2 hash می‌شود، اما **Protection رمزنگاری فایل نیست** و نباید برای نگهداری اطلاعات محرمانه به‌عنوان امنیت فایل در نظر گرفته شود.


## Sort، Filter و View State

Sort روی Range مقدار، Formula، Style و Validation را با Row جابه‌جا می‌کند و Relative/Absolute Reference را رعایت می‌کند. Range دارای Merge قبل از Sort باید Unmerge شود.

Filter چندشرطی مقدار داده را تغییر نمی‌دهد و فقط Rowهای نامنطبق را مخفی می‌کند. View State شامل Freeze، عرض و Visibility ستون، Rowهای مخفی و Filterها در JSON Workbook ذخیره می‌شود.


## Note و Hyperlink

هر سلول می‌تواند Note و Hyperlink مستقل داشته باشد. Note با علامت گوشه و Tooltip نمایش داده می‌شود. Hyperlink ظاهر Accent/Underline دارد و در DoubleClick فقط رویداد `HyperlinkActivated` را ایجاد می‌کند؛ کتابخانه URL را خودکار اجرا نمی‌کند.

`RTSpreadsheetCellInfoDialog` برای ویرایش این دو مورد آماده است و JSON Workbook آن‌ها را ذخیره می‌کند.


## Named Range و Cross-Sheet

Formula می‌تواند به Sheet دیگر ارجاع دهد: `Sheet1!A1` یا برای نام دارای فاصله `'Sales 1405'!B2:C10`.

با تغییر نام Sheet، Referenceهای وابسته بازنویسی می‌شوند و با حذف Sheet به `#REF!` تبدیل می‌شوند. Named Range با `DefineName` یا `RTSpreadsheetNameManager` تعریف می‌شود و در JSON/XLSX نگهداری می‌شود. Circular Reference بین Sheetها نیز تشخیص داده می‌شود.
