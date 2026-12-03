using System.Text.Json;
namespace RT.WinForms.Grid;
public sealed record RTGridFilterState(string Column,RTFilterOperator Operator,string? Value);
public sealed record RTGridDistinctState(string Column,string[] Values);
public sealed record RTGridGroupState(string Column,RTGroupInterval Interval,decimal NumericRangeSize,string? Caption);
public sealed record RTGridViewState(
    string Layout,
    string SearchText,
    IReadOnlyList<RTGridFilterState> Filters,
    IReadOnlyList<RTGridFilterState> AutoFilters,
    IReadOnlyList<RTGridDistinctState> DistinctFilters,
    IReadOnlyList<RTSort> Sorts,
    IReadOnlyList<string> Groups,
    IReadOnlyList<RTGridGroupState>? GroupDescriptors=null);
public static class RTGridViewStateCodec
{
    public static string Serialize(RTGridViewState state)=>JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true});
    public static RTGridViewState Deserialize(string json)=>JsonSerializer.Deserialize<RTGridViewState>(json)??throw new ArgumentException("Invalid grid view state.",nameof(json));
    public static string? EncodeValue(object? value)=>value switch
    {
        null=>null,
        DateTime d=>"dt:"+d.ToString("O",System.Globalization.CultureInfo.InvariantCulture),
        DateOnly d=>"do:"+d.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture),
        bool b=>"b:"+(b?"1":"0"),
        string s=>"s:"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)),
        IFormattable f=>"v:"+f.ToString(null,System.Globalization.CultureInfo.InvariantCulture),
        _=>"s:"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture)??string.Empty))
    };
    public static bool TryDecodeValue(string? encoded,Type type,out object? value)
    {
        value=null;if(encoded is null)return true;var target=Nullable.GetUnderlyingType(type)??type;
        try
        {
            if(encoded.StartsWith("dt:",StringComparison.Ordinal)&&target==typeof(DateTime)){value=DateTime.Parse(encoded[3..],System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.RoundtripKind);return true;}
            if(encoded.StartsWith("do:",StringComparison.Ordinal)&&target==typeof(DateOnly)){value=DateOnly.ParseExact(encoded[3..],"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);return true;}
            if(encoded.StartsWith("b:",StringComparison.Ordinal)&&target==typeof(bool)){value=encoded[2..]=="1";return true;}
            string raw=encoded.StartsWith("s:",StringComparison.Ordinal)?System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(encoded[2..])):encoded.StartsWith("v:",StringComparison.Ordinal)?encoded[2..]:encoded;
            if(target==typeof(string)){value=raw;return true;}
            if(target.IsEnum){value=Enum.Parse(target,raw,true);return true;}
            value=Convert.ChangeType(raw,target,System.Globalization.CultureInfo.InvariantCulture);return true;
        }
        catch(Exception ex)when(ex is FormatException or InvalidCastException or OverflowException or ArgumentException){value=null;return false;}
    }
}