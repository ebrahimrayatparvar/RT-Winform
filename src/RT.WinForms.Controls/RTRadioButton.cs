using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTRadioButton:RadioButton
{
    private bool hover;
    public RTRadioButton()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        AutoSize=false;Size=new Size(150,28);Cursor=Cursors.Hand;RTThemeManager.Changed+=ThemeChanged;
    }
    private void ThemeChanged(object? s,EventArgs e)=>Invalidate();
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int size=Math.Min(LogicalToDeviceUnits(18),Height-4);int y=(Height-size)/2;bool rtl=RightToLeft==RightToLeft.Yes;int x=rtl?Width-size-2:2;var circle=new Rectangle(x,y,size,size);
        using var outer=new Pen(Enabled?(hover||Checked?t.Accent:t.Border):p.Disabled,Math.Max(1,LogicalToDeviceUnits(2)));e.Graphics.DrawEllipse(outer,circle);
        if(Checked){var inner=Rectangle.Inflate(circle,-Math.Max(3,size/4),-Math.Max(3,size/4));using var b=new SolidBrush(t.Accent);e.Graphics.FillEllipse(b,inner);}
        var textRect=rtl?new Rectangle(2,0,Math.Max(1,x-8),Height):new Rectangle(circle.Right+8,0,Math.Max(1,Width-circle.Right-10),Height);
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
        TextRenderer.DrawText(e.Graphics,Text,Font,textRect,Enabled?t.Text:p.Disabled,flags);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,textRect);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}