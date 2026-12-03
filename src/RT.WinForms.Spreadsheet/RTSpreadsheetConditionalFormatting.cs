using System.Globalization;

namespace RT.WinForms.Spreadsheet;

public readonly record struct RTCellRange(RTCellAddress Start,RTCellAddress End)
{
    public int FirstRow=>Math.Min(Start.Row,End.Row);
    public int LastRow=>Math.Max(Start.Row,End.Row);
    public int FirstColumn=>Math.Min(Start.Column,End.Column);
    public int LastColumn=>Math.Max(Start.Column,End.Column);
    public bool Contains(RTCellAddress address)=>address.Row>=FirstRow&&address.Row<=LastRow&&address.Column>=FirstColumn&&address.Column<=LastColumn;
    public override string ToString()=>Start.Equals(End)?Start.ToString():Start+":"+End;
    public static bool TryParse(string text,out RTCellRange range)
    {
        range=default;var parts=(text??"").Split(':',StringSplitOptions.TrimEntries);if(parts.Length is <1 or >2||!RTCellAddress.TryParse(parts[0],out var first))return false;
        RTCellAddress last=first;if(parts.Length==2&&!RTCellAddress.TryParse(parts[1],out last))return false;range=new(first,last);return true;
    }
}

public enum RTConditionalOperator
{
    Equals,NotEquals,Greater,GreaterOrEqual,Less,LessOrEqual,Between,Contains,StartsWith,EndsWith,IsBlank,IsNotBlank
}

public sealed record RTSpreadsheetConditionalRule(
    string Range,
    RTConditionalOperator Operator,
    string? Value,
    string? SecondValue,
    RTSpreadsheetCellStyle Style,
    bool StopIfTrue=true)
{
    public bool Matches(RTCellAddress address,object? actual)
    {
        if(!RTCellRange.TryParse(Range,out var range)||!range.Contains(address))return false;
        bool blank=actual is null||actual is string s&&string.IsNullOrWhiteSpace(s);
        if(Operator==RTConditionalOperator.IsBlank)return blank;
        if(Operator==RTConditionalOperator.IsNotBlank)return !blank;
        if(blank)return false;
        string text=Convert.ToString(actual,CultureInfo.CurrentCulture)??"";
        if(Operator==RTConditionalOperator.Contains)return text.Contains(Value??"",StringComparison.CurrentCultureIgnoreCase);
        if(Operator==RTConditionalOperator.StartsWith)return text.StartsWith(Value??"",StringComparison.CurrentCultureIgnoreCase);
        if(Operator==RTConditionalOperator.EndsWith)return text.EndsWith(Value??"",StringComparison.CurrentCultureIgnoreCase);
        int cmp=Compare(actual,Value);return Operator switch{
            RTConditionalOperator.Equals=>cmp==0,
            RTConditionalOperator.NotEquals=>cmp!=0,
            RTConditionalOperator.Greater=>cmp>0,
            RTConditionalOperator.GreaterOrEqual=>cmp>=0,
            RTConditionalOperator.Less=>cmp<0,
            RTConditionalOperator.LessOrEqual=>cmp<=0,
            RTConditionalOperator.Between=>cmp>=0&&Compare(actual,SecondValue)<=0,
            _=>false};
    }

    private static int Compare(object actual,string? expected)
    {
        if(actual is DateTime d&&RT.WinForms.Core.RTCalendar.TryParse(expected??"",out var date))return d.CompareTo(date);
        if(actual is DateOnly day&&RT.WinForms.Core.RTCalendar.TryParse(expected??"",out var parsed))return day.CompareTo(DateOnly.FromDateTime(parsed));
        if(actual is TimeOnly time&&TimeOnly.TryParse(expected,CultureInfo.CurrentCulture,DateTimeStyles.None,out var t))return time.CompareTo(t);
        if(IsNumber(actual)&&decimal.TryParse(expected,NumberStyles.Number,CultureInfo.CurrentCulture,out var number))return Convert.ToDecimal(actual,CultureInfo.CurrentCulture).CompareTo(number);
        return StringComparer.CurrentCultureIgnoreCase.Compare(Convert.ToString(actual,CultureInfo.CurrentCulture),expected??"");
    }
    private static bool IsNumber(object value)=>value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
}
