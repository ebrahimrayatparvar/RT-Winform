using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTPropertyGrid:PropertyGrid
{
    [DefaultValue(true)]public bool ApplyGlobalFont{get;set;}=true;
    public RTPropertyGrid()
    {
        ToolbarVisible=true;HelpVisible=true;PropertySort=PropertySort.Categorized;RTThemeManager.Changed+=ThemeChanged;RTSettings.Changed+=SettingsChanged;ApplyTheme();
    }
    private void ApplyTheme()
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;
        ViewBackColor=t.Surface;ViewForeColor=t.Text;HelpBackColor=p.SurfaceAlt;HelpForeColor=t.Text;CommandsBackColor=p.SurfaceAlt;CommandsForeColor=t.Text;LineColor=t.Border;CategoryForeColor=t.Accent;BackColor=t.Surface;
        if(ApplyGlobalFont&&!string.IsNullOrWhiteSpace(RTThemeManager.Profile.FontFamily))Font=new Font(RTThemeManager.Profile.FontFamily,Font.Size,Font.Style,Font.Unit);
        Invalidate(true);
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void SettingsChanged(object? s,EventArgs e){RightToLeft=RTSettings.Current.RightToLeft?RightToLeft.Yes:RightToLeft.No;ApplyTheme();}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;RTSettings.Changed-=SettingsChanged;}base.Dispose(disposing);}
}