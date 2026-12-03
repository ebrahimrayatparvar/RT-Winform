using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTCheckBox:CheckBox
{
    private bool hover;
    public RTCheckBox()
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
        int size=Math.Min(LogicalToDeviceUnits(18),Height-4);int y=(Height-size)/2;bool rtl=RightToLeft==RightToLeft.Yes;int x=rtl?Width-size-2:2;
        var box=new Rectangle(x,y,size,size);Color border=Enabled?(hover?t.Accent:t.Border):p.Disabled;Color fill=Checked?t.Accent:t.Surface;
        using(var path=RTRenderer.Rounded(box,LogicalToDeviceUnits(4))){using var b=new SolidBrush(fill);using var pen=new Pen(border,Math.Max(1,LogicalToDeviceUnits(1)));e.Graphics.FillPath(b,path);e.Graphics.DrawPath(pen,path);}
        if(CheckState==CheckState.Checked){using var pen=new Pen(t.AccentText,Math.Max(2,LogicalToDeviceUnits(2))){StartCap=LineCap.Round,EndCap=LineCap.Round};e.Graphics.DrawLines(pen,new[]{new PointF(box.Left+box.Width*.23f,box.Top+box.Height*.52f),new PointF(box.Left+box.Width*.43f,box.Top+box.Height*.72f),new PointF(box.Left+box.Width*.78f,box.Top+box.Height*.30f)});}
        else if(CheckState==CheckState.Indeterminate){using var b=new SolidBrush(t.AccentText);var r=Rectangle.Inflate(box,-size/4,-size/4);e.Graphics.FillRectangle(b,r);}
        var textRect=rtl?new Rectangle(2,0,Math.Max(1,x-8),Height):new Rectangle(box.Right+8,0,Math.Max(1,Width-box.Right-10),Height);
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
        TextRenderer.DrawText(e.Graphics,Text,Font,textRect,Enabled?t.Text:p.Disabled,flags);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,textRect);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}