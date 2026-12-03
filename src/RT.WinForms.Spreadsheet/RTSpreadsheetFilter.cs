using System.Globalization;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public enum RTSpreadsheetFilterOperator
{
    Equals,NotEquals,Contains,StartsWith,EndsWith,Greater,GreaterOrEqual,Less,LessOrEqual,IsBlank,IsNotBlank
}

public sealed record RTSpreadsheetFilter(int Column,RTSpreadsheetFilterOperator Operator,string? Value)
{
    public bool Matches(object? actual)
    {
        bool blank=actual is null||actual is string s&&string.IsNullOrWhiteSpace(s);
        if(Operator==RTSpreadsheetFilterOperator.IsBlank)return blank;
        if(Operator==RTSpreadsheetFilterOperator.IsNotBlank)return !blank;
        if(blank)return false;
        string text=Convert.ToString(actual,CultureInfo.CurrentCulture)??"";
        return Operator switch{
            RTSpreadsheetFilterOperator.Contains=>text.Contains(Value??"",StringComparison.CurrentCultureIgnoreCase),
            RTSpreadsheetFilterOperator.StartsWith=>text.StartsWith(Value??"",StringComparison.CurrentCultureIgnoreCase),
            RTSpreadsheetFilterOperator.EndsWith=>text.EndsWith(Value??"",StringComparison.CurrentCultureIgnoreCase),
            RTSpreadsheetFilterOperator.Equals=>Compare(actual,Value)==0,
            RTSpreadsheetFilterOperator.NotEquals=>Compare(actual,Value)!=0,
            RTSpreadsheetFilterOperator.Greater=>Compare(actual,Value)>0,
            RTSpreadsheetFilterOperator.GreaterOrEqual=>Compare(actual,Value)>=0,
            RTSpreadsheetFilterOperator.Less=>Compare(actual,Value)<0,
            RTSpreadsheetFilterOperator.LessOrEqual=>Compare(actual,Value)<=0,
            _=>true};
    }

    private static int Compare(object actual,string? expected)
    {
        if(actual is DateTime d&&RTCalendar.TryParse(expected??"",out var date))return d.CompareTo(date);
        if(actual is DateOnly day&&RTCalendar.TryParse(expected??"",out var parsed))return day.CompareTo(DateOnly.FromDateTime(parsed));
        if(actual is TimeOnly time&&TimeOnly.TryParse(expected,CultureInfo.CurrentCulture,DateTimeStyles.None,out var t))return time.CompareTo(t);
        if(IsNumber(actual)&&decimal.TryParse(expected,NumberStyles.Number,CultureInfo.CurrentCulture,out var number))return Convert.ToDecimal(actual,CultureInfo.CurrentCulture).CompareTo(number);
        return StringComparer.CurrentCultureIgnoreCase.Compare(Convert.ToString(actual,CultureInfo.CurrentCulture),expected??"");
    }

    private static bool IsNumber(object value)=>value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
}
