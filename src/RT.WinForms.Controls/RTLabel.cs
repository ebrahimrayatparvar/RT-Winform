using RT.WinForms.Core;
namespace RT.WinForms.Controls;
/// <summary>Theme-aware native Label with standard WinForms behavior.</summary>
public class RTLabel : Label
{
    public RTLabel() { AutoSize = true; ApplyTheme(); RTThemeManager.Changed += ThemeChanged; }
    private void ThemeChanged(object? sender, EventArgs e) => ApplyTheme();
    private void ApplyTheme() { BackColor = RTThemeManager.Current.Surface; ForeColor = RTThemeManager.Current.Text; Invalidate(); }
    protected override void Dispose(bool disposing) { if (disposing) RTThemeManager.Changed -= ThemeChanged; base.Dispose(disposing); }
}