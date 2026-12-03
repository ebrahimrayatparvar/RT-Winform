using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTPanel:Panel
{
    private int radius;
    private int borderThickness;
    private Color borderColor=Color.Empty;
    [DefaultValue(0)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);UpdateRegion();Invalidate();}}
    [DefaultValue(0)]public int BorderThickness{get=>borderThickness;set{borderThickness=Math.Clamp(value,0,8);Invalidate();}}
    [DefaultValue(typeof(Color),"Empty")]public Color BorderColor{get=>borderColor;set{borderColor=value;Invalidate();}}
    [DefaultValue(false)]public bool ClipToRoundedCorners{get;set;}
    public RTPanel(){DoubleBuffered=true;ResizeRedraw=true;ApplyTheme();RTThemeManager.Changed+=OnThemeChanged;}
    private void OnThemeChanged(object? s,EventArgs e){ApplyTheme();UpdateRegion();Invalidate();}
    private void ApplyTheme(){BackColor=RTThemeManager.Current.Surface;ForeColor=RTThemeManager.Current.Text;}
    protected override void OnResize(EventArgs e){base.OnResize(e);UpdateRegion();}
    private void UpdateRegion()
    {
        if(!ClipToRoundedCorners||radius<=0||Width<=0||Height<=0){var old=Region;Region=null;old?.Dispose();return;}
        using var path=RTRenderer.Rounded(ClientRectangle,LogicalToDeviceUnits(radius));var next=new Region(path);var previous=Region;Region=next;previous?.Dispose();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);if(borderThickness<=0)return;var rect=Rectangle.Inflate(ClientRectangle,-borderThickness/2-1,-borderThickness/2-1);if(rect.Width<1||rect.Height<1)return;
        e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));using var pen=new Pen(borderColor.IsEmpty?RTThemeManager.Current.Border:borderColor,Math.Max(1,LogicalToDeviceUnits(borderThickness)));e.Graphics.DrawPath(pen,path);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=OnThemeChanged;base.Dispose(disposing);}
}