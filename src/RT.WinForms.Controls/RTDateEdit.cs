using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTDateEdit : TextBox
{
    private DateTime? value;
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public DateTime? Value { get => value; set { if(this.value==value) return; this.value=value; RefreshDisplay(); ValueChanged?.Invoke(this,EventArgs.Empty); } }
    public event EventHandler? ValueChanged;
    public RTDateEdit() { RTCalendar.Changed += CalendarChanged; RTThemeManager.Changed += ThemeChanged; ApplyTheme(); }
    private void CalendarChanged(object? s, EventArgs e) => RefreshDisplay();
    private void RefreshDisplay() => Text=value.HasValue ? RTCalendar.Format(value.Value) : string.Empty;
    private void ThemeChanged(object? s, EventArgs e) => ApplyTheme();
    private void ApplyTheme() { BackColor=RTThemeManager.Current.Surface; ForeColor=RTThemeManager.Current.Text; }
    protected override void OnValidating(CancelEventArgs e) { if(string.IsNullOrWhiteSpace(Text)) Value=null; else if(RTCalendar.TryParse(Text,out var parsed)) { if(value?.Date != parsed.Date) Value=parsed; RefreshDisplay(); } else e.Cancel=true; base.OnValidating(e); }
    protected override void Dispose(bool disposing) { if(disposing) { RTCalendar.Changed-=CalendarChanged; RTThemeManager.Changed-=ThemeChanged; } base.Dispose(disposing); }
}