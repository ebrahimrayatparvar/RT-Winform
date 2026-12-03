using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTTableLayoutPanel : TableLayoutPanel
{
    private bool alternateSurface;
    private bool useThemePadding;

    [DefaultValue(false)]public bool AlternateSurface{get=>alternateSurface;set{alternateSurface=value;ApplyTheme();}}
    [DefaultValue(false)]public bool UseThemePadding{get=>useThemePadding;set{useThemePadding=value;ApplyTheme();}}

    public RTTableLayoutPanel(){DoubleBuffered=true;ApplyTheme();RTThemeManager.Changed+=ThemeChanged;}
    private void ThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var p=RTThemeManager.Profile;BackColor=alternateSurface?p.Palette.SurfaceAlt:p.Theme.Surface;ForeColor=p.Theme.Text;if(useThemePadding)Padding=new Padding(p.Metrics.Spacing);Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}