using System.Drawing;
namespace RT.WinForms.Core;
public enum RTSkin { ModernLight, ModernDark, Flat, Classic, Fluent, HighContrast, Ocean, Emerald, Rose }
public enum RTDensity { Compact, Comfortable, Spacious }
public sealed record RTTheme(Color Surface,Color Text,Color Accent,Color AccentText,Color Border,int Radius)
{
    public static RTTheme FromSkin(RTSkin skin)=>RTThemeProfile.FromSkin(skin).Theme;
}
public sealed record RTThemePalette(
    Color SurfaceAlt,Color Hover,Color Pressed,Color MutedText,Color Disabled,
    Color Success,Color Warning,Color Danger,Color Info);
public sealed record RTThemeMetrics(int Radius,int ControlHeight,int Spacing,int BorderWidth);
public sealed record RTThemeProfile(RTTheme Theme,RTThemePalette Palette,RTThemeMetrics Metrics,string FontFamily)
{
    public static RTThemeProfile FromSkin(RTSkin skin,RTDensity density=RTDensity.Comfortable)
    {
        int h=density switch{RTDensity.Compact=>30,RTDensity.Spacious=>42,_=>36};
        int s=density switch{RTDensity.Compact=>6,RTDensity.Spacious=>12,_=>8};
        return skin switch
        {
            RTSkin.ModernDark=>Make(Color.FromArgb(30,33,45),Color.FromArgb(42,45,59),Color.WhiteSmoke,Color.FromArgb(113,83,220),Color.White,Color.FromArgb(80,84,100),8,h,s),
            RTSkin.Flat=>Make(Color.White,Color.FromArgb(248,250,252),Color.FromArgb(30,41,59),Color.FromArgb(37,99,235),Color.White,Color.FromArgb(203,213,225),0,h,s),
            RTSkin.Classic=>new(new(SystemColors.Control,SystemColors.ControlText,SystemColors.Highlight,SystemColors.HighlightText,SystemColors.ControlDark,0),new(SystemColors.ControlLight,SystemColors.ControlLight,SystemColors.ControlDark,SystemColors.GrayText,SystemColors.InactiveCaptionText,Color.Green,Color.Goldenrod,Color.Firebrick,SystemColors.Highlight),new(0,h,s,1),"Segoe UI"),
            RTSkin.HighContrast=>new(new(SystemColors.Window,SystemColors.WindowText,SystemColors.Highlight,SystemColors.HighlightText,SystemColors.WindowText,0),new(SystemColors.Window,SystemColors.Highlight,SystemColors.Highlight,SystemColors.GrayText,SystemColors.GrayText,SystemColors.Highlight,SystemColors.Highlight,SystemColors.Highlight,SystemColors.Highlight),new(0,h,s,2),"Segoe UI"),
            RTSkin.Fluent=>Make(Color.FromArgb(250,250,252),Color.FromArgb(244,244,247),Color.FromArgb(31,31,31),Color.FromArgb(0,95,184),Color.White,Color.FromArgb(225,225,230),10,h,s),
            RTSkin.Ocean=>Make(Color.FromArgb(247,251,253),Color.FromArgb(235,247,251),Color.FromArgb(18,50,62),Color.FromArgb(0,122,153),Color.White,Color.FromArgb(180,214,224),10,h,s),
            RTSkin.Emerald=>Make(Color.FromArgb(248,252,250),Color.FromArgb(236,248,241),Color.FromArgb(24,52,40),Color.FromArgb(5,150,105),Color.White,Color.FromArgb(185,220,204),10,h,s),
            RTSkin.Rose=>Make(Color.FromArgb(255,249,251),Color.FromArgb(253,239,244),Color.FromArgb(62,31,42),Color.FromArgb(225,29,72),Color.White,Color.FromArgb(235,190,204),10,h,s),
            _=>Make(Color.White,Color.FromArgb(248,250,252),Color.FromArgb(30,41,59),Color.FromArgb(79,70,229),Color.White,Color.FromArgb(203,213,225),8,h,s)
        };
    }
    private static RTThemeProfile Make(Color surface,Color alt,Color text,Color accent,Color accentText,Color border,int radius,int h,int spacing)
    {
        var palette=new RTThemePalette(alt,Blend(surface,accent,.08),Blend(surface,accent,.16),Blend(text,surface,.45),Blend(text,surface,.7),Color.FromArgb(22,163,74),Color.FromArgb(217,119,6),Color.FromArgb(220,38,38),Color.FromArgb(2,132,199));
        return new(new(surface,text,accent,accentText,border,radius),palette,new(radius,h,spacing,1),"Segoe UI");
    }
    private static Color Blend(Color a,Color b,double f){int L(int x,int y)=>(int)Math.Round(x+(y-x)*f);return Color.FromArgb(L(a.A,b.A),L(a.R,b.R),L(a.G,b.G),L(a.B,b.B));}
}
// Apply on the UI thread. Controls unsubscribe from Changed when disposed.
public static class RTThemeManager
{
    public static RTThemeProfile Profile{get;private set;}=RTThemeProfile.FromSkin(RTSkin.ModernLight);
    public static RTTheme Current=>Profile.Theme;
    public static event EventHandler? Changed;
    public static void Apply(RTTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        var old=Profile;
        Profile=new RTThemeProfile(theme,old.Palette,new(theme.Radius,old.Metrics.ControlHeight,old.Metrics.Spacing,old.Metrics.BorderWidth),old.FontFamily);
        Changed?.Invoke(null,EventArgs.Empty);
    }
    public static void Apply(RTSkin skin,RTDensity density=RTDensity.Comfortable){ApplyProfile(RTThemeProfile.FromSkin(skin,density));}
    public static void ApplyProfile(RTThemeProfile profile){ArgumentNullException.ThrowIfNull(profile);Profile=profile;Changed?.Invoke(null,EventArgs.Empty);}
    public static void ApplyAccent(Color accent)
    {
        var p=Profile;var t=p.Theme with{Accent=accent};Profile=p with{Theme=t,Palette=p.Palette with{Hover=RTRenderer.Blend(t.Surface,accent,.08),Pressed=RTRenderer.Blend(t.Surface,accent,.16)}};Changed?.Invoke(null,EventArgs.Empty);
    }
}
