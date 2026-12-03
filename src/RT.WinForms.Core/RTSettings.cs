using System.Globalization;
using System.Text.Json;
namespace RT.WinForms.Core;
public sealed record RTApplicationSettings(RTSkin Skin=RTSkin.ModernLight,RTCalendarKind Calendar=RTCalendarKind.Gregorian,string Culture="en-US",bool RightToLeft=false);
public static class RTSettings
{
    public static RTApplicationSettings Current{get;private set;}=new();
    public static event EventHandler? Changed;
    public static void Apply(RTApplicationSettings value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if(!Enum.IsDefined(value.Skin)||!Enum.IsDefined(value.Calendar))throw new ArgumentException("Unknown skin or calendar.");
        var culture=CultureInfo.GetCultureInfo(value.Culture);
        Current=value;CultureInfo.CurrentCulture=culture;CultureInfo.CurrentUICulture=culture;
        RTThemeManager.Apply(value.Skin);RTCalendar.Apply(value.Calendar);Changed?.Invoke(null,EventArgs.Empty);
    }
    public static void Save(string path){File.WriteAllText(path,JsonSerializer.Serialize(Current,new JsonSerializerOptions{WriteIndented=true}));}
    public static void Load(string path)=>Apply(JsonSerializer.Deserialize<RTApplicationSettings>(File.ReadAllText(path))??throw new FormatException("Invalid settings."));
}
public static class RTLocalization
{
    private static readonly Dictionary<string,Dictionary<string,string>> resources=new(StringComparer.OrdinalIgnoreCase);
    public static void Register(string culture,IReadOnlyDictionary<string,string> translations){CultureInfo.GetCultureInfo(culture);resources[culture]=translations.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);}
    public static string Text(string key,string? fallback=null)
    {
        var c=CultureInfo.CurrentUICulture;
        while(!string.IsNullOrEmpty(c.Name)){if(resources.TryGetValue(c.Name,out var table)&&table.TryGetValue(key,out var value))return value;c=c.Parent;}
        return fallback??key;
    }
}