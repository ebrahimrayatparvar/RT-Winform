using System.Globalization;
namespace RT.WinForms.Grid;
public static class RTGridAutoFilterParser
{
    public static bool TryParse(string column,Type valueType,string? text,out RTFilter? filter,out string? error)
    {
        filter=null;error=null;text=(text??string.Empty).Trim();
        if(text.Length==0)return true;
        if(text.Equals("null",StringComparison.OrdinalIgnoreCase)){filter=new(column,RTFilterOperator.IsNull,null);return true;}
        if(text.Equals("!null",StringComparison.OrdinalIgnoreCase)||text.Equals("not null",StringComparison.OrdinalIgnoreCase)){filter=new(column,RTFilterOperator.IsNotNull,null);return true;}
        var op=RTFilterOperator.Equals;string valueText=text;
        foreach(var prefix in new[]{">=","<=","!=","<>",">","<","="})
        {
            if(!text.StartsWith(prefix,StringComparison.Ordinal))continue;
            valueText=text[prefix.Length..].Trim();
            op=prefix switch{">="=>RTFilterOperator.GreaterOrEqual,"<="=>RTFilterOperator.LessOrEqual,"!=" or "<>"=>RTFilterOperator.NotEquals,">"=>RTFilterOperator.Greater,"<"=>RTFilterOperator.Less,_=>RTFilterOperator.Equals};
            break;
        }
        var target=Nullable.GetUnderlyingType(valueType)??valueType;
        if(target==typeof(string)&&ReferenceEquals(valueText,text)){filter=new(column,RTFilterOperator.Contains,text);return true;}
        if(valueText.Length==0){error="A filter value is required.";return false;}
        if(target.IsEnum)
        {
            if(Enum.TryParse(target,valueText,true,out var enumValue)){filter=new(column,op,enumValue);return true;}
            error="Invalid enum value.";return false;
        }
        if(!RTGridQuery.TryParseValue(valueText,valueType,out var value)){error="Invalid filter value.";return false;}
        filter=new(column,op,value);return true;
    }
}