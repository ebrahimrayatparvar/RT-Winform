using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public enum RTLabelTone{Default,Muted,Accent,Success,Warning,Danger,Info}

public class RTLabel : Label
{
    private RTLabelTone tone;
    private bool transparentBackground;

    [DefaultValue(RTLabelTone.Default)]public RTLabelTone Tone{get=>tone;set{tone=value;ApplyTheme();}}
    [DefaultValue(false)]public bool TransparentBackground{get=>transparentBackground;set{transparentBackground=value;ApplyTheme();}}

    public RTLabel(){AutoSize=true;ApplyTheme();RTThemeManager.Changed+=ThemeChanged;}
    private void ThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme()
    {
        var p=RTThemeManager.Profile;
        BackColor=transparentBackground?Color.Transparent:p.Theme.Surface;
        ForeColor=tone switch{RTLabelTone.Muted=>p.Palette.MutedText,RTLabelTone.Accent=>p.Theme.Accent,RTLabelTone.Success=>p.Palette.Success,RTLabelTone.Warning=>p.Palette.Warning,RTLabelTone.Danger=>p.Palette.Danger,RTLabelTone.Info=>p.Palette.Info,_=>p.Theme.Text};
        Invalidate();
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}