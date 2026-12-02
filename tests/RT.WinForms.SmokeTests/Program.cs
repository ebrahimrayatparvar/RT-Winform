using RT.WinForms.Core;
static void Check(bool result, string name) { if (!result) throw new Exception(name); Console.WriteLine("PASS: " + name); }
var date = new DateTime(2024, 3, 20);
Check(RTCalendar.DisplayCalendar == RTCalendarKind.Gregorian, "Default Gregorian");
Check(RTCalendar.Format(date) == "2024/03/20", "Gregorian display");
RTCalendar.Apply(RTCalendarKind.Persian);
Check(RTCalendar.Format(date) == "1403/01/01", "Persian display");
Check(RTCalendar.TryParse("۱۴۰۳/۰۱/۰۱", out var parsed) && parsed == date, "Persian digit round trip");
Check(!RTCalendar.TryParse("1403/13/01", out _), "Invalid month");
Check(!RTCalendar.TryParse("1402/12/30", out _), "Invalid non-leap day");
Check(RTCalendar.TryParse("1403/12/30", out _), "Valid leap day");
RTCalendar.Apply(RTCalendarKind.Gregorian);
Check(RTCalendar.Format(date) == "2024/03/20", "Switch back");