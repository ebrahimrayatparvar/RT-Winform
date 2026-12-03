using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public sealed record RTStepItem(string Caption,string? Description=null);
public class RTStepProgress:Control
{
    private RTStepItem[] steps=Array.Empty<RTStepItem>();private int current;
    [DefaultValue(0)]public int CurrentStep{get=>current;set{int next=steps.Length==0?0:Math.Clamp(value,0,steps.Length-1);if(current==next)return;current=next;Invalidate();CurrentStepChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(Orientation.Horizontal)]public Orientation Orientation{get;set;}
    public event EventHandler? CurrentStepChanged;
    public RTStepProgress(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(520,82);RTThemeManager.Changed+=Changed;}
    public void SetSteps(IEnumerable<RTStepItem> values){steps=values.ToArray();current=steps.Length==0?0:Math.Min(current,steps.Length-1);Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);if(steps.Length==0)return;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int d=Math.Max(20,LogicalToDeviceUnits(26));
        if(Orientation==Orientation.Horizontal)
        {
            int left=d,right=Width-d,y=d;float step=steps.Length==1?0:(float)(right-left)/(steps.Length-1);using var line=new Pen(t.Border,2);e.Graphics.DrawLine(line,left,y,right,y);
            for(int i=0;i<steps.Length;i++){int x=(int)Math.Round(left+step*i);DrawNode(e.Graphics,new Point(x,y),d,i,t,p);var text=new Rectangle(x-(int)step/2,y+d/2+5,Math.Max(60,(int)step),Height-y-d/2-5);TextRenderer.DrawText(e.Graphics,steps[i].Caption,Font,text,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.Top|TextFormatFlags.EndEllipsis);}
        }
        else
        {
            int top=d,bottom=Height-d,x=d;float step=steps.Length==1?0:(float)(bottom-top)/(steps.Length-1);using var line=new Pen(t.Border,2);e.Graphics.DrawLine(line,x,top,x,bottom);
            for(int i=0;i<steps.Length;i++){int y=(int)Math.Round(top+step*i);DrawNode(e.Graphics,new Point(x,y),d,i,t,p);var text=new Rectangle(x+d/2+8,y-d/2,Math.Max(10,Width-x-d),d);TextRenderer.DrawText(e.Graphics,steps[i].Caption,Font,text,t.Text,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
        }
    }
    private void DrawNode(Graphics g,Point c,int d,int index,RTTheme t,RTThemePalette p)
    {
        bool done=index<current,active=index==current;Color fill=done||active?t.Accent:p.SurfaceAlt;using var b=new SolidBrush(fill);using var pen=new Pen(active?t.Accent:t.Border,active?3:1);g.FillEllipse(b,c.X-d/2,c.Y-d/2,d,d);g.DrawEllipse(pen,c.X-d/2,c.Y-d/2,d,d);
        string text=done?"✓":(index+1).ToString();TextRenderer.DrawText(g,text,Font,new Rectangle(c.X-d/2,c.Y-d/2,d,d),done||active?t.AccentText:t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}