using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTPictureBox : PictureBox
{
    private int cornerRadius;
    private int borderThickness;
    private Color borderColor=Color.Empty;

    [DefaultValue(0)]public int CornerRadius{get=>cornerRadius;set{cornerRadius=Math.Max(0,value);UpdateRegion();Invalidate();}}
    [DefaultValue(0)]public int BorderThickness{get=>borderThickness;set{borderThickness=Math.Clamp(value,0,12);Invalidate();}}
    [DefaultValue(typeof(Color),"Empty")]public Color BorderColor{get=>borderColor;set{borderColor=value;Invalidate();}}

    public RTPictureBox(){SizeMode=PictureBoxSizeMode.Zoom;ApplyTheme();RTThemeManager.Changed+=ThemeChanged;}
    private void ThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){BackColor=RTThemeManager.Current.Surface;ForeColor=RTThemeManager.Current.Text;Invalidate();}
    protected override void OnResize(EventArgs e){base.OnResize(e);UpdateRegion();}
    private void UpdateRegion()
    {
        var old=Region;
        if(cornerRadius<=0||Width<=1||Height<=1){Region=null;old?.Dispose();return;}
        using var path=RTRenderer.Rounded(new Rectangle(0,0,Width,Height),LogicalToDeviceUnits(cornerRadius));
        Region=new Region(path);old?.Dispose();
    }
    protected override void OnPaint(PaintEventArgs pe)
    {
        base.OnPaint(pe);
        if(borderThickness<=0||Width<=1||Height<=1)return;
        pe.Graphics.SmoothingMode=SmoothingMode.AntiAlias;int half=Math.Max(1,LogicalToDeviceUnits(borderThickness))/2;
        var rect=new Rectangle(half,half,Math.Max(1,Width-half*2-1),Math.Max(1,Height-half*2-1));
        using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(cornerRadius));
        using var pen=new Pen(borderColor.IsEmpty?RTThemeManager.Current.Border:borderColor,Math.Max(1,LogicalToDeviceUnits(borderThickness)));
        pe.Graphics.DrawPath(pen,path);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}