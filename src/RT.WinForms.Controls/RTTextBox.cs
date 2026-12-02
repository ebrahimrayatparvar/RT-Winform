using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

/// <summary>A themed native text editor with standard IME, clipboard and keyboard behavior.</summary>
public class RTTextBox : TextBox
{
    public RTTextBox()
    {
        BorderStyle = BorderStyle.FixedSingle;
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