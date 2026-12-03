using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTGroupPanel:GroupBox
{
    private bool collapsible;
    private bool collapsed;
    private int expandedHeight;
    private readonly Dictionary<Control,bool> childVisibility=new();

    [DefaultValue(false)]public bool Collapsible{get=>collapsible;set{collapsible=value;Invalidate();}}
    [DefaultValue(false)]public bool Collapsed{get=>collapsed;set=>SetCollapsed(value);}
    [DefaultValue(34)]public int CollapsedHeight{get;set;}=34;
    public event EventHandler? CollapsedChanged;

    public RTGroupPanel()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        Padding=new Padding(12,28,12,12);RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }

    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Invalidate();}

    public void ToggleCollapsed(){if(Collapsible)SetCollapsed(!collapsed);}
    public void Expand()=>SetCollapsed(false);
    public void Collapse()=>SetCollapsed(true);

    private void SetCollapsed(bool value)
    {
        if(collapsed==value)return;
        if(value)
        {
            expandedHeight=Math.Max(Height,CollapsedHeight+1);childVisibility.Clear();
            foreach(Control child in Controls){childVisibility[child]=child.Visible;child.Visible=false;}
            if(Dock is DockStyle.None or DockStyle.Top or DockStyle.Bottom)Height=Math.Max(24,LogicalToDeviceUnits(CollapsedHeight));
        }
        else
        {
            if((Dock is DockStyle.None or DockStyle.Top or DockStyle.Bottom)&&expandedHeight>0)Height=expandedHeight;
            foreach(Control child in Controls)if(childVisibility.TryGetValue(child,out bool visible))child.Visible=visible;
            childVisibility.Clear();
        }
        collapsed=value;Invalidate();CollapsedChanged?.Invoke(this,EventArgs.Empty);
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if(collapsed&&e.Control is not null){childVisibility[e.Control]=e.Control.Visible;e.Control.Visible=false;}
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if(!collapsible||e.Button!=MouseButtons.Left)return;
        int header=Math.Max(LogicalToDeviceUnits(CollapsedHeight),Font.Height+12);
        if(e.Y<=header){ToggleCollapsed();Focus();}
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int top=Math.Max(10,Font.Height/2+3);var rect=new Rectangle(1,top,Math.Max(1,Width-3),Math.Max(1,Height-top-2));
        using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(t.Radius));using var fill=new SolidBrush(t.Surface);using var pen=new Pen(t.Border);e.Graphics.FillPath(fill,path);e.Graphics.DrawPath(pen,path);

        var size=TextRenderer.MeasureText(Text,Font);bool rtl=RightToLeft==RightToLeft.Yes;int glyphSpace=collapsible?20:0;
        int textX=rtl?Width-size.Width-18-glyphSpace:16+glyphSpace;var textRect=new Rectangle(textX,0,size.Width+8,Font.Height+8);
        using var mask=new SolidBrush(t.Surface);e.Graphics.FillRectangle(mask,textRect);TextRenderer.DrawText(e.Graphics,Text,Font,textRect,t.Text,TextFormatFlags.VerticalCenter|(rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left));

        if(collapsible)
        {
            int gx=rtl?Width-18:10,gy=Math.Max(5,Font.Height/2);using var glyphPen=new Pen(t.Accent,2){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
            if(collapsed)e.Graphics.DrawLines(glyphPen,new[]{new Point(gx,gy),new Point(gx+5,gy+5),new Point(gx,gy+10)});
            else e.Graphics.DrawLines(glyphPen,new[]{new Point(gx,gy+2),new Point(gx+5,gy+7),new Point(gx+10,gy+2)});
        }
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}