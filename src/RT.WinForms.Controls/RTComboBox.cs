using RT.WinForms.Core;
namespace RT.WinForms.Controls;

/// <summary>A themed native combo box retaining WinForms data binding and accessibility.</summary>
public class RTComboBox : ComboBox
{
    public RTComboBox()
    {
        FlatStyle = FlatStyle.Flat;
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