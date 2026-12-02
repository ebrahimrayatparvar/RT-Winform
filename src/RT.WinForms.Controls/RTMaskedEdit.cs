using RT.WinForms.Core;
namespace RT.WinForms.Controls;
/// <summary>Theme-aware native MaskedTextBox with standard WinForms behavior.</summary>
public class RTMaskedEdit : MaskedTextBox
{
    public RTMaskedEdit() {  ApplyTheme(); RTThemeManager.Changed += ThemeChanged; }
    private void ThemeChanged(object? sender, EventArgs e) => ApplyTheme();
    private void ApplyTheme() { BackColor = RTThemeManager.Current.Surface; ForeColor = RTThemeManager.Current.Text; Invalidate(); }
    protected override void Dispose(bool disposing) { if (disposing) RTThemeManager.Changed -= ThemeChanged; base.Dispose(disposing); }
}