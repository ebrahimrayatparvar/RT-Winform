using System.Globalization;
using System.Text.Json;
namespace RT.WinForms.Core;
public sealed record RTApplicationSettings(RTSkin Skin=RTSkin.ModernLight,RTCalendarKind Calendar=RTCalendarKind.Gregorian,string Culture="en-US",bool RightToLeft=false,RTDensity Density=RTDensity.Comfortable);
public static class RTSettings
{
    public static RTApplicationSettings Current{get;private set;}=new();
    public static event EventHandler? Changed;
    public static void Apply(RTApplicationSettings value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if(!Enum.IsDefined(value.Skin)||!Enum.IsDefined(value.Calendar)||!Enum.IsDefined(value.Density))throw new ArgumentException("Unknown skin, calendar or density.");
        var culture=CultureInfo.GetCultureInfo(value.Culture);
        Current=value;CultureInfo.CurrentCulture=culture;CultureInfo.CurrentUICulture=culture;
        RTThemeManager.Apply(value.Skin,value.Density);RTCalendar.Apply(value.Calendar);Changed?.Invoke(null,EventArgs.Empty);
    }
    public static void ApplyTo(Control root)
    {
        ArgumentNullException.ThrowIfNull(root);RTAccessibility.ApplyDirection(root,Current.RightToLeft);
        var profile=RTThemeManager.Profile;
        if(!string.IsNullOrWhiteSpace(profile.FontFamily))root.Font=new Font(profile.FontFamily,root.Font.Size,root.Font.Style,root.Font.Unit);
    }
    public static void Save(string path)
    {
        var full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);string temp=full+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(Current,new JsonSerializerOptions{WriteIndented=true}));File.Move(temp,full,true);
    }
    public static void Load(string path)=>Apply(JsonSerializer.Deserialize<RTApplicationSettings>(File.ReadAllText(path))??throw new FormatException("Invalid settings."));
}
public static class RTLocalization
{
    private static readonly Dictionary<string,Dictionary<string,string>> resources=new(StringComparer.OrdinalIgnoreCase);
    static RTLocalization(){RegisterDefaults();}
    public static void Register(string culture,IReadOnlyDictionary<string,string> translations){CultureInfo.GetCultureInfo(culture);resources[culture]=translations.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);}
    public static string Text(string key,string? fallback=null)
    {
        var c=CultureInfo.CurrentUICulture;
        while(!string.IsNullOrEmpty(c.Name)){if(resources.TryGetValue(c.Name,out var table)&&table.TryGetValue(key,out var value))return value;c=c.Parent;}
        return fallback??key;
    }
    public static void RegisterDefaults()
    {
        Register("en",new Dictionary<string,string>{{"Common.OK","OK"},{"Common.Cancel","Cancel"},{"Common.Apply","Apply"},{"Common.Search","Search"},{"Common.Up","Up"},{"Common.Down","Down"},{"Common.Reset","Reset"},{"Grid.Columns","Columns"},{"Grid.ColumnManager","Column Manager"},{"Grid.Frozen","Frozen"},{"Grid.Width","Width"},{"Grid.ShowAll","Show all"},{"Grid.HideAll","Hide all"},{"Grid.ClearFilters","Clear filters"},{"Grid.Ungroup","Ungroup"},{"Dialog.Select","Select"},{"Message.Yes","Yes"},{"Message.No","No"},{"Message.Retry","Retry"},{"Message.Abort","Abort"},{"Message.Ignore","Ignore"},{"Calendar.Today","Today"},{"Common.Clear","Clear"},{"Grid.Filter","Filter"},{"Grid.Values","Values"},{"Grid.SelectAll","Select all"},{"CommandPalette.Title","Command Palette"},{"Export.Title","Export"},{"Export.Format","Format"},{"Export.DateMode","Date mode"},{"Export.Rtl","Right-to-left"},{"Export.Export","Export"},{"Scheduler.Appointment","Appointment"},{"Scheduler.Title","Title"},{"Scheduler.Start","Start"},{"Scheduler.End","End"},{"Scheduler.Location","Location"},{"Scheduler.Resource","Resource"},{"Scheduler.Accent","Accent"},{"Scheduler.Recurrence","Recurrence"},{"Scheduler.Frequency","Frequency"},{"Scheduler.Interval","Interval"},{"Scheduler.Occurrences","Occurrences"},{"Scheduler.EndDate","End date"},{"Scheduler.WeekDays","Week days"},{"Scheduler.Count","Count"},{"Scheduler.Until","Until"},{"Scheduler.NewAppointment","New appointment"},{"Scheduler.Validation","Title, start and a valid end time are required."},{"Spreadsheet.ReplaceWith","Replace with"},{"Spreadsheet.Formulas","Formulas"},{"Spreadsheet.ReplaceAll","Replace all"},{"Spreadsheet.Replaced","replaced"},{"Spreadsheet.Wrap","Wrap"},{"Spreadsheet.ClearFormat","Clear format"},{"Spreadsheet.ValidationType","Validation"},{"Spreadsheet.AllowedValues","Allowed values"},{"Spreadsheet.ErrorMessage","Error message"},{"Spreadsheet.AllowBlank","Allow blank"},{"Spreadsheet.Minimum","Minimum"},{"Spreadsheet.Maximum","Maximum"},{"Spreadsheet.DataValidation","Data validation"},{"Spreadsheet.ConditionalFormatting","Conditional formatting"},{"Spreadsheet.Range","Range"},{"Spreadsheet.Operator","Operator"},{"Spreadsheet.Value","Value"},{"Spreadsheet.SecondValue","Second value"},{"Spreadsheet.ForeColor","Text color"},{"Spreadsheet.BackColor","Background"},{"Spreadsheet.Bold","Bold"},{"Spreadsheet.Italic","Italic"},{"Spreadsheet.StopIfTrue","Stop if true"},{"Spreadsheet.InvalidRule","Enter a valid range and rule."},{"Spreadsheet.Undo","Undo"},{"Spreadsheet.Redo","Redo"},{"Spreadsheet.InsertRow","Insert row"},{"Spreadsheet.DeleteRow","Delete row"},{"Spreadsheet.InsertColumn","Insert column"},{"Spreadsheet.DeleteColumn","Delete column"},{"Spreadsheet.Freeze","Freeze panes"},{"Spreadsheet.Unfreeze","Unfreeze"},{"Spreadsheet.AddSheet","Add sheet"},{"Spreadsheet.RenameSheet","Rename sheet"},{"Spreadsheet.DeleteSheet","Delete sheet"},{"Spreadsheet.SheetName","Sheet name"},{"Spreadsheet.DuplicateSheet","A sheet with this name already exists."},{"Spreadsheet.ConfirmDeleteSheet","Delete the selected sheet?"},{"Spreadsheet.Workbook","Workbook"},{"Spreadsheet.Save","Save"},{"Spreadsheet.Open","Open"},{"Spreadsheet.ImportCsv","Import CSV"},{"Spreadsheet.ExportCsv","Export CSV"}});
        Register("fa",new Dictionary<string,string>{{"Common.OK","تأیید"},{"Common.Cancel","انصراف"},{"Common.Apply","اعمال"},{"Common.Search","جستجو"},{"Common.Up","بالا"},{"Common.Down","پایین"},{"Common.Reset","بازنشانی"},{"Grid.Columns","ستون‌ها"},{"Grid.ColumnManager","مدیریت ستون‌ها"},{"Grid.Frozen","ثابت"},{"Grid.Width","عرض"},{"Grid.ShowAll","نمایش همه"},{"Grid.HideAll","مخفی‌کردن همه"},{"Grid.ClearFilters","حذف فیلترها"},{"Grid.Ungroup","حذف گروه‌بندی"},{"Dialog.Select","انتخاب"},{"Message.Yes","بله"},{"Message.No","خیر"},{"Message.Retry","تلاش مجدد"},{"Message.Abort","توقف"},{"Message.Ignore","نادیده گرفتن"},{"Calendar.Today","امروز"},{"Common.Clear","پاک کردن"},{"Grid.Filter","فیلتر"},{"Grid.Values","مقادیر"},{"Grid.SelectAll","انتخاب همه"},{"CommandPalette.Title","پالت فرمان"},{"Export.Title","خروجی"},{"Export.Format","فرمت"},{"Export.DateMode","نوع تاریخ"},{"Export.Rtl","راست به چپ"},{"Export.Export","خروجی گرفتن"},{"Scheduler.Appointment","قرار"},{"Scheduler.Title","عنوان"},{"Scheduler.Start","شروع"},{"Scheduler.End","پایان"},{"Scheduler.Location","مکان"},{"Scheduler.Resource","منبع"},{"Scheduler.Accent","رنگ"},{"Scheduler.Recurrence","تکرار"},{"Scheduler.Frequency","نوع تکرار"},{"Scheduler.Interval","فاصله"},{"Scheduler.Occurrences","دفعات"},{"Scheduler.EndDate","تاریخ پایان"},{"Scheduler.WeekDays","روزهای هفته"},{"Scheduler.Count","تعداد"},{"Scheduler.Until","تا تاریخ"},{"Scheduler.NewAppointment","قرار جدید"},{"Scheduler.Validation","عنوان، زمان شروع و پایان معتبر الزامی است."},{"Spreadsheet.ReplaceWith","جایگزین با"},{"Spreadsheet.Formulas","فرمول‌ها"},{"Spreadsheet.ReplaceAll","جایگزینی همه"},{"Spreadsheet.Replaced","مورد جایگزین شد"},{"Spreadsheet.Wrap","شکستن متن"},{"Spreadsheet.ClearFormat","پاک‌کردن قالب"},{"Spreadsheet.ValidationType","اعتبارسنجی"},{"Spreadsheet.AllowedValues","مقادیر مجاز"},{"Spreadsheet.ErrorMessage","پیام خطا"},{"Spreadsheet.AllowBlank","اجازه مقدار خالی"},{"Spreadsheet.Minimum","حداقل"},{"Spreadsheet.Maximum","حداکثر"},{"Spreadsheet.DataValidation","اعتبارسنجی داده"},{"Spreadsheet.ConditionalFormatting","قالب‌بندی شرطی"},{"Spreadsheet.Range","بازه"},{"Spreadsheet.Operator","شرط"},{"Spreadsheet.Value","مقدار"},{"Spreadsheet.SecondValue","مقدار دوم"},{"Spreadsheet.ForeColor","رنگ متن"},{"Spreadsheet.BackColor","پس‌زمینه"},{"Spreadsheet.Bold","پررنگ"},{"Spreadsheet.Italic","مورب"},{"Spreadsheet.StopIfTrue","توقف در صورت تطبیق"},{"Spreadsheet.InvalidRule","بازه و قانون معتبر وارد کنید."},{"Spreadsheet.Undo","واگرد"},{"Spreadsheet.Redo","انجام مجدد"},{"Spreadsheet.InsertRow","درج سطر"},{"Spreadsheet.DeleteRow","حذف سطر"},{"Spreadsheet.InsertColumn","درج ستون"},{"Spreadsheet.DeleteColumn","حذف ستون"},{"Spreadsheet.Freeze","ثابت‌کردن پنل"},{"Spreadsheet.Unfreeze","برداشتن ثبات"},{"Spreadsheet.AddSheet","افزودن شیت"},{"Spreadsheet.RenameSheet","تغییر نام شیت"},{"Spreadsheet.DeleteSheet","حذف شیت"},{"Spreadsheet.SheetName","نام شیت"},{"Spreadsheet.DuplicateSheet","شیتی با این نام وجود دارد."},{"Spreadsheet.ConfirmDeleteSheet","شیت انتخاب‌شده حذف شود؟"},{"Spreadsheet.Workbook","دفترکار"},{"Spreadsheet.Save","ذخیره"},{"Spreadsheet.Open","باز کردن"},{"Spreadsheet.ImportCsv","ورود CSV"},{"Spreadsheet.ExportCsv","خروجی CSV"}});
    }
}
