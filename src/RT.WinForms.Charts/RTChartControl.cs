using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;
public enum RTChartKind { Bar, Line, Area, Pie, Scatter }
public sealed record RTChartPoint(string Label,double Value);
public class RTChartControl:Control
{
    private RTChartPoint[] points=Array.Empty<RTChartPoint>();
    private RTChartKind kind;
    [DefaultValue(RTChartKind.Bar)]public RTChartKind Kind{get=>kind;set{kind=value;Invalidate();}}
    public void SetPoints(IEnumerable<RTChartPoint> values){ArgumentNullException.ThrowIfNull(values);var p=values.ToArray();if(p.Any(x=>!double.IsFinite(x.Value)||Math.Abs(x.Value)>1e100))throw new ArgumentException("Values must be finite and within the supported range.");points=p;Invalidate();}
    public RTChartControl(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(500,260);RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var g=e.Graphics;g.Clear(t.Surface);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(points.Length==0){TextRenderer.DrawText(g,"No data",Font,ClientRectangle,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        var p=new Rectangle(52,12,Width-66,Height-48);if(p.Width<10||p.Height<10)return;
        if(kind==RTChartKind.Pie)
        {
            double total=points.Where(x=>x.Value>0).Sum(x=>x.Value);if(total<=0)return;float start=-90;
            int d=Math.Min(p.Width,p.Height);var pie=new Rectangle(p.X+(p.Width-d)/2,p.Y,d,d);
            for(int i=0;i<points.Length;i++){if(points[i].Value<=0)continue;float sweep=(float)(points[i].Value/total*360);using var b=new SolidBrush(ColorFromIndex(i));g.FillPie(b,pie,start,sweep);start+=sweep;}return;
        }
        double min=Math.Min(0,points.Min(x=>x.Value)),max=Math.Max(0,points.Max(x=>x.Value));if(min==max)max=min+1;
        float Y(double y)=>(float)(p.Bottom-(y-min)/(max-min)*p.Height);
        float step=(float)p.Width/points.Length;
        using var axis=new Pen(t.Border);using var accent=new Pen(t.Accent,2);
        for(int i=0;i<=4;i++){double v=min+(max-min)*i/4;float y=Y(v);g.DrawLine(axis,p.Left,y,p.Right,y);TextRenderer.DrawText(g,v.ToString("G3"),Font,new Rectangle(0,(int)y-9,48,18),t.Text,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);}
        var coords=points.Select((v,i)=>new PointF(p.Left+step*(i+.5f),Y(v.Value))).ToArray();
        if(kind==RTChartKind.Area&&coords.Length>1){using var b=new SolidBrush(Color.FromArgb(65,t.Accent));g.FillPolygon(b,new[]{new PointF(coords[0].X,Y(0))}.Concat(coords).Append(new PointF(coords[^1].X,Y(0))).ToArray());}
        if((kind==RTChartKind.Line||kind==RTChartKind.Area)&&coords.Length>1)g.DrawLines(accent,coords);
        using var fill=new SolidBrush(t.Accent);
        for(int i=0;i<coords.Length;i++){var pt=coords[i];if(kind==RTChartKind.Bar)g.FillRectangle(fill,pt.X-step*.32f,Math.Min(pt.Y,Y(0)),Math.Max(1,step*.64f),Math.Max(1,Math.Abs(Y(0)-pt.Y)));else g.FillEllipse(fill,pt.X-3,pt.Y-3,6,6);if(step>=42)TextRenderer.DrawText(g,points[i].Label,Font,new Rectangle((int)(p.Left+i*step),p.Bottom+4,(int)step,24),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);}
    }
    private static Color ColorFromIndex(int i){Color[] palette={Color.RoyalBlue,Color.MediumPurple,Color.SeaGreen,Color.Goldenrod,Color.IndianRed,Color.Teal};return palette[i%palette.Length];}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}