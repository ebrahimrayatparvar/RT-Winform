using System.Globalization;
namespace RT.WinForms.Core;
public enum RTCalendarKind { Gregorian, Persian }
public static class RTCalendar
{
    public static RTCalendarKind DisplayCalendar { get; private set; }
    public static event EventHandler? Changed;
    public static void Apply(RTCalendarKind kind) { if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind)); if (DisplayCalendar == kind) return; DisplayCalendar = kind; Changed?.Invoke(null, EventArgs.Empty); }
    public static string Format(DateTime value)
    {
        if (DisplayCalendar == RTCalendarKind.Gregorian) return value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);
        var p = new PersianCalendar();
        return FormattableString.Invariant($"{p.GetYear(value):0000}/{p.GetMonth(value):00}/{p.GetDayOfMonth(value):00}");
    }
    public static bool TryParse(string? text, out DateTime value)
    {
        value = default;
        if (text is null) return false;
        text = string.Concat(text.Trim().Select(c => c is >= '\u06f0' and <= '\u06f9' ? (char)('0'+c-'\u06f0') : c is >= '\u0660' and <= '\u0669' ? (char)('0'+c-'\u0660') : c));
        if (DisplayCalendar == RTCalendarKind.Gregorian) return DateTime.TryParseExact(text,"yyyy/MM/dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out value);
        var parts = text.Split('/');
        if (parts.Length != 3 || !int.TryParse(parts[0], NumberStyles.None,CultureInfo.InvariantCulture,out int y) || !int.TryParse(parts[1], NumberStyles.None,CultureInfo.InvariantCulture,out int m) || !int.TryParse(parts[2], NumberStyles.None,CultureInfo.InvariantCulture,out int d)) return false;
        try { value = new PersianCalendar().ToDateTime(y,m,d,0,0,0,0); return true; } catch (ArgumentOutOfRangeException) { return false; }
    }
}