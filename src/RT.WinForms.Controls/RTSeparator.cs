using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTSeparator:Control
{
    private Orientation orientation;
    [DefaultValue(Orientation.Horizontal)]public Orientation Orientation{get=>orientation;set{orientation=value;Invalidate();}}
    public RTSeparator(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(180,8);RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using var pen=new Pen(RTThemeManager.Current.Border);if(orientation==Orientation.Horizontal)e.Graphics.DrawLine(pen,0,Height/2,Width,Height/2);else e.Graphics.DrawLine(pen,Width/2,0,Width/2,Height);}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}