using RT.WinForms.Core;
using System.Globalization;
namespace RT.WinForms.Grid;
public enum RTFilterOperator { Equals, NotEquals, Contains, StartsWith, Greater, GreaterOrEqual, Less, LessOrEqual, IsNull, IsNotNull }
public sealed record RTFilter(string Column, RTFilterOperator Operator, object? Value);
public sealed record RTSort(string Column,bool Descending=false);
public static class RTGridQuery
{
    public static Func<T,bool> Compile<T>(IReadOnlyDictionary<string,Func<T,object?>> selectors,IEnumerable<RTFilter> filters)
    {
        var tests=filters.Select(f=>(Select:selectors[f.Column],Filter:f)).ToArray();
        return item=>tests.All(t=>Matches(t.Select(item),t.Filter));
    }
    public static Comparison<T> Compare<T>(IReadOnlyDictionary<string,Func<T,object?>> selectors,IEnumerable<RTSort> sorts)
    {
        var keys=sorts.Select(s=>(Select:selectors[s.Column],s.Descending)).ToArray();
        return (a,b)=>{foreach(var k in keys){int result=CompareValue(k.Select(a),k.Select(b));if(result!=0)return k.Descending?-Math.Sign(result):Math.Sign(result);}return 0;};
    }
    public static bool Matches(object? actual,RTFilter filter)
    {
        if(actual==DBNull.Value)actual=null;
        if(filter.Operator==RTFilterOperator.IsNull)return actual is null;
        if(filter.Operator==RTFilterOperator.IsNotNull)return actual is not null;
        if(filter.Operator is RTFilterOperator.Contains or RTFilterOperator.StartsWith)
        {if(actual is not string a||filter.Value is not string b)return false;return filter.Operator==RTFilterOperator.Contains?a.Contains(b,StringComparison.OrdinalIgnoreCase):a.StartsWith(b,StringComparison.OrdinalIgnoreCase);}
        int c=CompareValue(actual,filter.Value);
        return filter.Operator switch{RTFilterOperator.Equals=>c==0,RTFilterOperator.NotEquals=>c!=0,RTFilterOperator.Greater=>actual is not null&&filter.Value is not null&&c>0,RTFilterOperator.GreaterOrEqual=>actual is not null&&filter.Value is not null&&c>=0,RTFilterOperator.Less=>actual is not null&&filter.Value is not null&&c<0,RTFilterOperator.LessOrEqual=>actual is not null&&filter.Value is not null&&c<=0,_=>false};
    }
    public static int CompareValue(object? a,object? b)
    {
        if(a==DBNull.Value)a=null;if(b==DBNull.Value)b=null;
        if(a is null)return b is null?0:-1;if(b is null)return 1;
        if(a is string s&&b is string t)return StringComparer.OrdinalIgnoreCase.Compare(s,t);
        if(a.GetType()!=b.GetType())throw new ArgumentException("Filter and column values must have matching types.");
        return a is IComparable comparable?comparable.CompareTo(b):throw new ArgumentException("Column type is not comparable.");
    }
    public static bool TryParseValue(string text,Type type,out object? value)
    {
        type=Nullable.GetUnderlyingType(type)??type;value=null;
        if(type==typeof(string)){value=text;return true;}
        if(type==typeof(DateTime)||type==typeof(DateOnly)){if(!RTCalendar.TryParse(text,out var date))return false;value=type==typeof(DateOnly)?(object)DateOnly.FromDateTime(date):date;return true;}
        if(type==typeof(TimeOnly)){if(TimeOnly.TryParse(text,CultureInfo.CurrentCulture,DateTimeStyles.None,out var time)||TimeOnly.TryParse(text,CultureInfo.InvariantCulture,DateTimeStyles.None,out time)){value=time;return true;}return false;}
        if(type==typeof(Guid)){if(Guid.TryParse(text,out var guid)){value=guid;return true;}return false;}
        if(type.IsEnum){if(Enum.TryParse(type,text,true,out var parsed)){value=parsed;return true;}return false;}
        try{value=Convert.ChangeType(text,type,CultureInfo.CurrentCulture);return true;}catch(Exception e)when(e is FormatException or InvalidCastException or OverflowException){return false;}
    }
}