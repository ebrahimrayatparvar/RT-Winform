using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;
public enum RTChartKind { Bar,Line,Area,Pie,Scatter,Doughnut,HorizontalBar }
public sealed record RTChartPoint(string Label,double Value);
public sealed record RTChartSeries(string Name,IReadOnlyList<RTChartPoint> Points,Color? Color=null);
public class RTChartControl:Control
{
    private RTChartSeries[] series=Array.Empty<RTChartSeries>();
    private RTChartKind kind;
    private bool showLegend=true;
    [DefaultValue(RTChartKind.Bar)]public RTChartKind Kind{get=>kind;set{kind=value;Invalidate();}}
    [DefaultValue(true)]public bool ShowLegend{get=>showLegend;set{showLegend=value;Invalidate();}}
    public void SetPoints(IEnumerable<RTChartPoint> values)=>SetSeries(new[]{new RTChartSeries("Series 1",values.ToArray())});
    public void SetSeries(IEnumerable<RTChartSeries> values)
    {
        ArgumentNullException.ThrowIfNull(values);var s=values.ToArray();
        if(s.Any(x=>x.Points.Any(p=>!double.IsFinite(p.Value)||Math.Abs(p.Value)>1e100)))throw new ArgumentException("Values must be finite and within the supported range.");
        series=s;Invalidate();
    }
    public RTChartControl(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(500,260);RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var g=e.Graphics;g.Clear(t.Surface);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(series.Length==0||series.All(s=>s.Points.Count==0)){TextRenderer.DrawText(g,"No data",Font,ClientRectangle,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        int legendWidth=showLegend&&series.Length>1?120:0;var plot=new Rectangle(52,12,Width-66-legendWidth,Height-48);if(plot.Width<30||plot.Height<30)return;
        if(kind is RTChartKind.Pie or RTChartKind.Doughnut){DrawPie(g,plot,t);DrawLegend(g,t);return;}
        var all=series.SelectMany(s=>s.Points).ToArray();double min=Math.Min(0,all.Min(x=>x.Value)),max=Math.Max(0,all.Max(x=>x.Value));if(min==max)max=min+1;
        float Y(double y)=>(float)(plot.Bottom-(y-min)/(max-min)*plot.Height);
        using var axis=new Pen(t.Border);for(int i=0;i<=4;i++){double v=min+(max-min)*i/4;float y=Y(v);g.DrawLine(axis,plot.Left,y,plot.Right,y);TextRenderer.DrawText(g,v.ToString("G3"),Font,new Rectangle(0,(int)y-9,48,18),t.Text,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);}
        var labels=series.OrderByDescending(x=>x.Points.Count).First().Points.Select(x=>x.Label).ToArray();int count=Math.Max(1,labels.Length);float step=(float)plot.Width/count;
        for(int si=0;si<series.Length;si++)
        {
            var s=series[si];var color=s.Color??ColorFromIndex(si,t.Accent);using var pen=new Pen(color,2);using var brush=new SolidBrush(color);
            var coords=s.Points.Select((v,i)=>new PointF(plot.Left+step*(i+.5f),Y(v.Value))).ToArray();
            if(kind==RTChartKind.Area&&coords.Length>1){using var area=new SolidBrush(Color.FromArgb(48,color));g.FillPolygon(area,new[]{new PointF(coords[0].X,Y(0))}.Concat(coords).Append(new PointF(coords[^1].X,Y(0))).ToArray());}
            if((kind==RTChartKind.Line||kind==RTChartKind.Area)&&coords.Length>1)g.DrawLines(pen,coords);
            for(int i=0;i<coords.Length;i++)
            {
                var pt=coords[i];
                if(kind==RTChartKind.Bar){float bw=Math.Max(2,step*.72f/series.Length);float x=plot.Left+step*i+step*.14f+bw*si;g.FillRectangle(brush,x,Math.Min(pt.Y,Y(0)),bw,Math.Max(1,Math.Abs(Y(0)-pt.Y)));}
                else if(kind==RTChartKind.HorizontalBar){float row=Math.Max(8,(float)plot.Height/count);float bh=Math.Max(3,row*.65f/series.Length);float zero=plot.Left+(float)((0-min)/(max-min)*plot.Width);float x=(float)(plot.Left+(s.Points[i].Value-min)/(max-min)*plot.Width);g.FillRectangle(brush,Math.Min(zero,x),plot.Top+i*row+row*.15f+bh*si,Math.Max(1,Math.Abs(x-zero)),bh);}
                else g.FillEllipse(brush,pt.X-3,pt.Y-3,6,6);
            }
        }
        if(kind!=RTChartKind.HorizontalBar&&step>=42)for(int i=0;i<labels.Length;i++)TextRenderer.DrawText(g,labels[i],Font,new Rectangle((int)(plot.Left+i*step),plot.Bottom+4,(int)step,24),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        DrawLegend(g,t);
    }
    private void DrawPie(Graphics g,Rectangle plot,RTTheme t)
    {
        var points=series[0].Points;double total=points.Where(x=>x.Value>0).Sum(x=>x.Value);if(total<=0)return;float start=-90;int d=Math.Min(plot.Width,plot.Height);var pie=new Rectangle(plot.X+(plot.Width-d)/2,plot.Y,d,d);
        for(int i=0;i<points.Count;i++){if(points[i].Value<=0)continue;float sweep=(float)(points[i].Value/total*360);using var b=new SolidBrush(ColorFromIndex(i,t.Accent));g.FillPie(b,pie,start,sweep);start+=sweep;}
        if(kind==RTChartKind.Doughnut){int inner=(int)(d*.52);using var hole=new SolidBrush(t.Surface);g.FillEllipse(hole,pie.X+(d-inner)/2,pie.Y+(d-inner)/2,inner,inner);}
    }
    private void DrawLegend(Graphics g,RTTheme t)
    {
        if(!showLegend||series.Length<=1)return;int x=Width-112,y=18;
        for(int i=0;i<series.Length;i++,y+=24){var color=series[i].Color??ColorFromIndex(i,t.Accent);using var b=new SolidBrush(color);g.FillRectangle(b,x,y+4,12,12);TextRenderer.DrawText(g,series[i].Name,Font,new Rectangle(x+18,y,88,22),t.Text,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);}
    }
    private static Color ColorFromIndex(int i,Color accent){Color[] palette={accent,Color.MediumPurple,Color.SeaGreen,Color.Goldenrod,Color.IndianRed,Color.Teal,Color.DeepSkyBlue,Color.Coral};return palette[i%palette.Length];}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}