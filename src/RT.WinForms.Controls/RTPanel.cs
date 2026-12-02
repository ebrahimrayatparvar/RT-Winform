using RT.WinForms.Core;
namespace RT.WinForms.Controls;

/// <summary>A lightweight themed container that preserves native layout behavior.</summary>
public class RTPanel : Panel
{
    public RTPanel()
    {
        DoubleBuffered = true;
        ApplyTheme();
        RTThemeManager.Changed += OnThemeChanged;
    }
    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();
    private void ApplyTheme()
    {
        BackColor = RTThemeManager.Current.Surface;
        ForeColor = RTThemeManager.Current.Text;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) RTThemeManager.Changed -= OnThemeChanged;
        base.Dispose(disposing);
    }
}