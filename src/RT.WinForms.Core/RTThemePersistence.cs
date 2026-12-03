using System.Text.Json;
namespace RT.WinForms.Core;

public sealed record RTThemeProfileData(
    string Surface,string Text,string Accent,string AccentText,string Border,int Radius,
    string SurfaceAlt,string Hover,string Pressed,string MutedText,string Disabled,
    string Success,string Warning,string Danger,string Info,
    int ControlHeight,int Spacing,int BorderWidth,string FontFamily);

public static class RTThemePersistence
{
    public static string Serialize(RTThemeProfile? profile=null)
    {
        profile??=RTThemeManager.Profile;var t=profile.Theme;var p=profile.Palette;var m=profile.Metrics;
        var data=new RTThemeProfileData(Hex(t.Surface),Hex(t.Text),Hex(t.Accent),Hex(t.AccentText),Hex(t.Border),t.Radius,
            Hex(p.SurfaceAlt),Hex(p.Hover),Hex(p.Pressed),Hex(p.MutedText),Hex(p.Disabled),Hex(p.Success),Hex(p.Warning),Hex(p.Danger),Hex(p.Info),
            m.ControlHeight,m.Spacing,m.BorderWidth,profile.FontFamily);
        return JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true});
    }
    public static RTThemeProfile Deserialize(string json)
    {
        var d=JsonSerializer.Deserialize<RTThemeProfileData>(json)??throw new ArgumentException("Invalid theme profile.",nameof(json));
        if(d.Radius<0||d.ControlHeight<18||d.ControlHeight>100||d.Spacing<0||d.Spacing>64||d.BorderWidth<0||d.BorderWidth>8||string.IsNullOrWhiteSpace(d.FontFamily))
            throw new ArgumentException("Invalid theme metrics.",nameof(json));
        return new RTThemeProfile(
            new RTTheme(ColorOf(d.Surface),ColorOf(d.Text),ColorOf(d.Accent),ColorOf(d.AccentText),ColorOf(d.Border),d.Radius),
            new RTThemePalette(ColorOf(d.SurfaceAlt),ColorOf(d.Hover),ColorOf(d.Pressed),ColorOf(d.MutedText),ColorOf(d.Disabled),ColorOf(d.Success),ColorOf(d.Warning),ColorOf(d.Danger),ColorOf(d.Info)),
            new RTThemeMetrics(d.Radius,d.ControlHeight,d.Spacing,d.BorderWidth),d.FontFamily);
    }
    public static void Save(string path,RTThemeProfile? profile=null)
    {
        string full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,Serialize(profile));
    }
    public static RTThemeProfile Load(string path)=>Deserialize(File.ReadAllText(path));
    private static string Hex(Color color)=>$"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    private static Color ColorOf(string value)
    {
        if(string.IsNullOrWhiteSpace(value))throw new FormatException("Theme color is empty.");string s=value.Trim().TrimStart('#');
        if(s.Length==6)s="FF"+s;if(s.Length!=8||!uint.TryParse(s,System.Globalization.NumberStyles.HexNumber,System.Globalization.CultureInfo.InvariantCulture,out var argb))throw new FormatException("Invalid theme color.");
        return Color.FromArgb((int)((argb>>24)&255),(int)((argb>>16)&255),(int)((argb>>8)&255),(int)(argb&255));
    }
}

public static class RTThemeTransition
{
    public static RTAnimation AnimateTo(RTThemeProfile target,TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(target);var start=RTThemeManager.Profile;var animation=new RTAnimation();
        animation.Start(duration,p=>RTThemeManager.ApplyProfile(Blend(start,target,p)));
        return animation;
    }
    private static RTThemeProfile Blend(RTThemeProfile a,RTThemeProfile b,double p)
    {
        Color C(Color x,Color y)=>RTRenderer.Blend(x,y,p);
        int I(int x,int y)=>(int)Math.Round(x+(y-x)*p);
        var at=a.Theme;var bt=b.Theme;var ap=a.Palette;var bp=b.Palette;var am=a.Metrics;var bm=b.Metrics;
        return new RTThemeProfile(
            new RTTheme(C(at.Surface,bt.Surface),C(at.Text,bt.Text),C(at.Accent,bt.Accent),C(at.AccentText,bt.AccentText),C(at.Border,bt.Border),I(at.Radius,bt.Radius)),
            new RTThemePalette(C(ap.SurfaceAlt,bp.SurfaceAlt),C(ap.Hover,bp.Hover),C(ap.Pressed,bp.Pressed),C(ap.MutedText,bp.MutedText),C(ap.Disabled,bp.Disabled),C(ap.Success,bp.Success),C(ap.Warning,bp.Warning),C(ap.Danger,bp.Danger),C(ap.Info,bp.Info)),
            new RTThemeMetrics(I(am.Radius,bm.Radius),I(am.ControlHeight,bm.ControlHeight),I(am.Spacing,bm.Spacing),I(am.BorderWidth,bm.BorderWidth)),
            p<.5?a.FontFamily:b.FontFamily);
    }
}