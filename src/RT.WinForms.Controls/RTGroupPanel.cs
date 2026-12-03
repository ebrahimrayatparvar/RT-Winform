using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTGroupPanel:GroupBox
{
    public RTGroupPanel()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        Padding=new Padding(12,28,12,12);RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int top=Math.Max(10,Font.Height/2+3);var rect=new Rectangle(1,top,Math.Max(1,Width-3),Math.Max(1,Height-top-2));
        using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(t.Radius));using var fill=new SolidBrush(t.Surface);using var pen=new Pen(t.Border);e.Graphics.FillPath(fill,path);e.Graphics.DrawPath(pen,path);
        var size=TextRenderer.MeasureText(Text,Font);bool rtl=RightToLeft==RightToLeft.Yes;int textX=rtl?Width-size.Width-18:16;var textRect=new Rectangle(textX,0,size.Width+8,Font.Height+8);
        using var mask=new SolidBrush(t.Surface);e.Graphics.FillRectangle(mask,textRect);TextRenderer.DrawText(e.Graphics,Text,Font,textRect,t.Text,TextFormatFlags.VerticalCenter|(rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left));
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}