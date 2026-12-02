using RT.WinForms.Core;
namespace RT.WinForms.Controls;

/// <summary>A themed decimal numeric editor using native range and increment semantics.</summary>
public class RTSpinEdit : NumericUpDown
{
    public RTSpinEdit()
    {
        ApplyTheme();
        RTThemeManager.Changed += OnThemeChanged;
    }
    private void OnThemeChanged(object? sender, EventArgs e) => ApplyTheme();
    private void ApplyTheme()
    {
        var theme = RTThemeManager.Current;
        BackColor = theme.Surface;
        ForeColor = theme.Text;
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) RTThemeManager.Changed -= OnThemeChanged;
        base.Dispose(disposing);
    }
}