using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTProgressBar : Control
{
    private int value;
    [DefaultValue(0)] public int Value { get => value; set { if(value is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(value)); if(this.value==value)return; this.value=value; Invalidate(); ValueChanged?.Invoke(this,EventArgs.Empty); } }
    public event EventHandler? ValueChanged;
    public RTProgressBar() { SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true); Size=new Size(180,20); RTThemeManager.Changed+=ThemeChanged; }
    private void ThemeChanged(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); var t=RTThemeManager.Current; using var track=new SolidBrush(t.Border); using var fill=new SolidBrush(t.Accent); e.Graphics.FillRectangle(track,ClientRectangle); int w=(int)((long)Width*Value/100); if(w>0)e.Graphics.FillRectangle(fill,RightToLeft==RightToLeft.Yes?Width-w:0,0,w,Height); }
    protected override void Dispose(bool disposing) { if(disposing)RTThemeManager.Changed-=ThemeChanged; base.Dispose(disposing); }
}