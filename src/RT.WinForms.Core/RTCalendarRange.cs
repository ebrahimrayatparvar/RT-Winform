using System.Globalization;
namespace RT.WinForms.Core;
public readonly record struct RTDateRange(DateTime StartInclusive,DateTime EndExclusive)
{
    public bool Contains(DateTime value)=>value>=StartInclusive&&value<EndExclusive;
}
public static class RTCalendarRange
{
    public static RTDateRange Month(RTCalendarKind calendar,int year,int month)
    {
        Calendar c=calendar switch{RTCalendarKind.Gregorian=>new GregorianCalendar(),RTCalendarKind.Persian=>new PersianCalendar(),_=>throw new ArgumentOutOfRangeException(nameof(calendar))};
        var start=c.ToDateTime(year,month,1,0,0,0,0);
        return new RTDateRange(start,c.AddMonths(start,1));
    }
}