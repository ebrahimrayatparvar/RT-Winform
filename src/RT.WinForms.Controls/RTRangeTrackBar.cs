using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(RangeChanged))]
public class RTRangeTrackBar:Control
{
    private decimal minimum,maximum=100,lower=25,upper=75;
    private int activeThumb;
    [DefaultValue(typeof(decimal),"0")]public decimal Minimum{get=>minimum;set{if(value>=maximum)throw new ArgumentOutOfRangeException(nameof(value));minimum=value;SetRange(Math.Max(lower,value),Math.Max(upper,value));}}
    [DefaultValue(typeof(decimal),"100")]public decimal Maximum{get=>maximum;set{if(value<=minimum)throw new ArgumentOutOfRangeException(nameof(value));maximum=value;SetRange(Math.Min(lower,value),Math.Min(upper,value));}}
    [DefaultValue(typeof(decimal),"25")]public decimal LowerValue{get=>lower;set=>SetRange(value,upper);}
    [DefaultValue(typeof(decimal),"75")]public decimal UpperValue{get=>upper;set=>SetRange(lower,value);}
    [DefaultValue(true)]public bool ShowValues{get;set;}=true;
    public event EventHandler? RangeChanged;
    public RTRangeTrackBar(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);Size=new Size(260,42);TabStop=true;Cursor=Cursors.Hand;RTThemeManager.Changed+=Changed;}
    public void SetRange(decimal lowerValue,decimal upperValue)
    {
        decimal l=Math.Clamp(lowerValue,minimum,maximum),u=Math.Clamp(upperValue,minimum,maximum);if(l>u)(l,u)=(u,l);if(lower==l&&upper==u)return;lower=l;upper=u;Invalidate();RangeChanged?.Invoke(this,EventArgs.Empty);
    }
    private double Ratio(decimal value)=>(double)((value-minimum)/(maximum-minimum));
    private decimal ValueAt(int x){int pad=LogicalToDeviceUnits(14);double r=Math.Clamp((double)(x-pad)/Math.Max(1,Width-pad*2),0,1);return minimum+(maximum-minimum)*(decimal)r;}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int pad=LogicalToDeviceUnits(14),y=Height/2,thickness=Math.Max(4,LogicalToDeviceUnits(5)),thumb=Math.Max(14,LogicalToDeviceUnits(16));int width=Math.Max(1,Width-pad*2);
        var track=new Rectangle(pad,y-thickness/2,width,thickness);RTRenderer.Fill(e.Graphics,track,thickness/2,p.Border,p.Border);
        int x1=pad+(int)Math.Round(width*Ratio(lower)),x2=pad+(int)Math.Round(width*Ratio(upper));var selected=new Rectangle(Math.Min(x1,x2),track.Y,Math.Max(1,Math.Abs(x2-x1)),track.Height);RTRenderer.Fill(e.Graphics,selected,thickness/2,t.Accent,t.Accent);
        DrawThumb(e.Graphics,new Point(x1,y),thumb,activeThumb==1,t,p);DrawThumb(e.Graphics,new Point(x2,y),thumb,activeThumb==2,t,p);
        if(ShowValues){var left=new Rectangle(x1-42,0,84,Math.Max(1,y-thumb/2-1));var right=new Rectangle(x2-42,0,84,Math.Max(1,y-thumb/2-1));TextRenderer.DrawText(e.Graphics,lower.ToString("G"),Font,left,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);TextRenderer.DrawText(e.Graphics,upper.ToString("G"),Font,right,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle);
    }
    private static void DrawThumb(Graphics g,Point c,int d,bool active,RTTheme t,RTThemePalette p){using var b=new SolidBrush(active?p.Hover:t.Surface);using var pen=new Pen(t.Accent,2);g.FillEllipse(b,c.X-d/2,c.Y-d/2,d,d);g.DrawEllipse(pen,c.X-d/2,c.Y-d/2,d,d);}
    private int NearestThumb(int x){int pad=LogicalToDeviceUnits(14),width=Math.Max(1,Width-pad*2);int a=pad+(int)(width*Ratio(lower)),b=pad+(int)(width*Ratio(upper));return Math.Abs(x-a)<=Math.Abs(x-b)?1:2;}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Focus();activeThumb=NearestThumb(e.X);Capture=true;UpdateActive(e.X);}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&activeThumb!=0)UpdateActive(e.X);}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;activeThumb=0;Invalidate();}
    private void UpdateActive(int x){decimal v=ValueAt(x);if(activeThumb==1)SetRange(Math.Min(v,upper),upper);else SetRange(lower,Math.Max(v,lower));}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        decimal step=(maximum-minimum)/100m;if(step<=0)step=1;
        if(keyData==Keys.Tab)return base.ProcessCmdKey(ref msg,keyData);
        if(keyData is Keys.Left or Keys.Down){if(activeThumb==2)UpperValue-=step;else LowerValue-=step;return true;}
        if(keyData is Keys.Right or Keys.Up){if(activeThumb==2)UpperValue+=step;else LowerValue+=step;return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}