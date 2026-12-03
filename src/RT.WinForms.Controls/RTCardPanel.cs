using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTCardPanel : Panel
{
    private int radius=12,shadow=4;private Color gradient=Color.Empty;
    [DefaultValue(12)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    [DefaultValue(4)]public int ShadowDepth{get=>shadow;set{shadow=Math.Clamp(value,0,24);Invalidate();}}
    [DefaultValue(typeof(Color),"Empty")]public Color GradientEnd{get=>gradient;set{gradient=value;Invalidate();}}
    public RTCardPanel(){DoubleBuffered=true;ResizeRedraw=true;Padding=new Padding(16);RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int d=LogicalToDeviceUnits(shadow);var b=Rectangle.Inflate(ClientRectangle,-d-1,-d-1);if(b.Width<=0||b.Height<=0)return;
        int r=LogicalToDeviceUnits(radius);RTRenderer.Shadow(e.Graphics,b,r,d,Color.FromArgb(65,0,0,0));
        RTRenderer.Fill(e.Graphics,b,r,t.Surface,gradient.IsEmpty?t.Surface:gradient);
        using var p=RTRenderer.Rounded(b,r);using var pen=new Pen(t.Border);e.Graphics.DrawPath(pen,p);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}