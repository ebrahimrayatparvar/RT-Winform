using System.ComponentModel;
using System.Globalization;
namespace RT.WinForms.Design;

public static class RTDesignCodeGenerator
{
    public static string GenerateInitializer(Control control,string variableName="control",bool includeDefaults=false)
    {
        ArgumentNullException.ThrowIfNull(control);
        if(string.IsNullOrWhiteSpace(variableName)||!System.Text.RegularExpressions.Regex.IsMatch(variableName,@"^[_A-Za-z][_A-Za-z0-9]*$"))throw new ArgumentException("Invalid C# variable name.",nameof(variableName));
        var properties=TypeDescriptor.GetProperties(control).Cast<PropertyDescriptor>()
            .Where(p=>p.IsBrowsable&&!p.IsReadOnly&&p.SerializationVisibility!=DesignerSerializationVisibility.Hidden&&SafeProperty(p.Name))
            .OrderBy(p=>p.Category,StringComparer.Ordinal).ThenBy(p=>p.DisplayName,StringComparer.Ordinal).ToArray();
        var values=new List<string>();
        foreach(var p in properties)
        {
            object? value;try{value=p.GetValue(control);}catch{continue;}
            if(!includeDefaults&&IsDefault(p,value))continue;
            if(!TryLiteral(value,p.PropertyType,out var literal))continue;
            values.Add($"    {p.Name} = {literal}");
        }
        var typeName=control.GetType().Name;
        if(values.Count==0)return $"var {variableName} = new {typeName}();";
        return $"var {variableName} = new {typeName}\n{{\n{string.Join(",\n",values)}\n}};";
    }
    private static bool SafeProperty(string name)=>name is not ("Parent" or "Site" or "Container" or "DataBindings" or "Controls" or "Handle" or "WindowTarget" or "BindingContext" or "ContextMenuStrip");
    private static bool IsDefault(PropertyDescriptor p,object? value)
    {
        if(p.Attributes[typeof(DefaultValueAttribute)] is DefaultValueAttribute d)return Equals(d.Value,value);
        try{return p.ShouldSerializeValue(null)==false;}catch{return false;}
    }
    private static bool TryLiteral(object? value,Type declared,out string literal)
    {
        literal="null";if(value is null)return !declared.IsValueType||Nullable.GetUnderlyingType(declared) is not null;
        switch(value)
        {
            case string s:literal="\"" + Escape(s) + "\"";return true;
            case char c:literal="'"+(c=='\''?"\\'":c=='\\'?"\\\\":c.ToString())+"'";return true;
            case bool b:literal=b?"true":"false";return true;
            case byte or sbyte or short or ushort or int:literal=Convert.ToString(value,CultureInfo.InvariantCulture)!;return true;
            case uint u:literal=u.ToString(CultureInfo.InvariantCulture)+"u";return true;
            case long l:literal=l.ToString(CultureInfo.InvariantCulture)+"L";return true;
            case ulong ul:literal=ul.ToString(CultureInfo.InvariantCulture)+"UL";return true;
            case float f when float.IsFinite(f):literal=f.ToString("R",CultureInfo.InvariantCulture)+"f";return true;
            case double d when double.IsFinite(d):literal=d.ToString("R",CultureInfo.InvariantCulture)+"d";return true;
            case decimal m:literal=m.ToString(CultureInfo.InvariantCulture)+"m";return true;
            case Enum e:literal=e.GetType().Name+"."+e;return true;
            case Color c when c.IsNamedColor:literal="Color."+c.Name;return true;
            case Color c:literal=$"Color.FromArgb({c.A}, {c.R}, {c.G}, {c.B})";return true;
            case Size s:literal=$"new Size({s.Width}, {s.Height})";return true;
            case Point p:literal=$"new Point({p.X}, {p.Y})";return true;
            case Padding p:literal=p.Left==p.Top&&p.Top==p.Right&&p.Right==p.Bottom?$"new Padding({p.Left})":$"new Padding({p.Left}, {p.Top}, {p.Right}, {p.Bottom})";return true;
            case DateTime dt:literal=$"new DateTime({dt.Ticks}L, DateTimeKind.{dt.Kind})";return true;
            case DateOnly dateOnly:literal=$"new DateOnly({dateOnly.Year}, {dateOnly.Month}, {dateOnly.Day})";return true;
            case TimeOnly timeOnly:literal=$"new TimeOnly({timeOnly.Ticks}L)";return true;
            case TimeSpan span:literal=$"TimeSpan.FromTicks({span.Ticks}L)";return true;
            case Font font:
                literal=$"new Font(\"{Escape(font.FontFamily.Name)}\", {font.Size.ToString("R",CultureInfo.InvariantCulture)}f, FontStyle.{font.Style}, GraphicsUnit.{font.Unit})";
                return true;
            default:return false;
        }
    }
    private static string Escape(string value)=>value
        .Replace("\\","\\\\",StringComparison.Ordinal)
        .Replace("\"","\\\"",StringComparison.Ordinal)
        .Replace("\r","\\r",StringComparison.Ordinal)
        .Replace("\n","\\n",StringComparison.Ordinal)
        .Replace("\t","\\t",StringComparison.Ordinal);
}
