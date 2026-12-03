using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;
public enum RTChartKind{Bar,Line,Area,Pie,Scatter,Doughnut,HorizontalBar,StackedBar}
public sealed record RTChartPoint(string Label,double Value);
public sealed record RTChartSeries(string Name,IReadOnlyList<RTChartPoint> Points,Color? Color=null);
public sealed record RTChartHit(string Series,int SeriesIndex,int PointIndex,RTChartPoint Point);
public sealed class RTChartHitEventArgs:EventArgs
{
    public RTChartHit Hit{get;}public RTChartHitEventArgs(RTChartHit hit)=>Hit=hit;
}
[Designer("RTControlDesigner")]
public class RTChartControl:Control
{
    private RTChartSeries[] series=Array.Empty<RTChartSeries>();
    private readonly List<(RectangleF Bounds,RTChartHit Hit)> hitRegions=new();
    private readonly ToolTip toolTip=new();
    private RTChartKind kind;
    private bool showLegend=true;
    private int viewStart,viewCount;
    private string title=string.Empty,xAxisTitle=string.Empty,yAxisTitle=string.Empty;
    private Point lastMouse;
    [DefaultValue(RTChartKind.Bar)]public RTChartKind Kind{get=>kind;set{kind=value;Invalidate();}}
    [DefaultValue(true)]public bool ShowLegend{get=>showLegend;set{showLegend=value;Invalidate();}}
    [DefaultValue(0)]public int MaxVisiblePoints{get;set;}
    [DefaultValue(true)]public bool EnableZoom{get;set;}=true;
    [DefaultValue("")]public string Title{get=>title;set{title=value??string.Empty;Invalidate();}}
    [DefaultValue("")]public string XAxisTitle{get=>xAxisTitle;set{xAxisTitle=value??string.Empty;Invalidate();}}
    [DefaultValue("")]public string YAxisTitle{get=>yAxisTitle;set{yAxisTitle=value??string.Empty;Invalidate();}}
    [DefaultValue(false)]public bool ShowPointValues{get;set;}
    public event EventHandler<RTChartHitEventArgs>? PointClicked;
    public event EventHandler<RTChartHitEventArgs>? PointHovered;
    public void SetPoints(IEnumerable<RTChartPoint> values)=>SetSeries(new[]{new RTChartSeries("Series 1",values.ToArray())});
    public void SetSeries(IEnumerable<RTChartSeries> values)
    {
        ArgumentNullException.ThrowIfNull(values);var s=values.Select(x=>x with{Points=x.Points.ToArray()}).ToArray();
        if(s.Any(x=>x.Points.Any(p=>!double.IsFinite(p.Value)||Math.Abs(p.Value)>1e100)))throw new ArgumentException("Values must be finite and within the supported range.");
        series=s;viewStart=0;viewCount=0;Invalidate();
    }
    public void AppendPoint(string seriesName,RTChartPoint point,int? maximumPoints=null)
    {
        if(!double.IsFinite(point.Value)||Math.Abs(point.Value)>1e100)throw new ArgumentException("Point value is invalid.",nameof(point));
        int index=Array.FindIndex(series,x=>x.Name==seriesName);if(index<0)throw new ArgumentException("Unknown series.",nameof(seriesName));
        var points=series[index].Points.Append(point).ToList();int max=maximumPoints??MaxVisiblePoints;if(max>0&&points.Count>max)points.RemoveRange(0,points.Count-max);
        series[index]=series[index] with{Points=points.ToArray()};if(viewCount==0)viewStart=0;Invalidate();
    }
    public void ResetZoom(){viewStart=0;viewCount=0;Invalidate();}
    public RTChartHit? HitTest(Point point)
    {
        for(int i=hitRegions.Count-1;i>=0;i--)if(hitRegions[i].Bounds.Contains(point))return hitRegions[i].Hit;return null;
    }
    public RTChartControl()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        Size=new Size(500,260);TabStop=true;RTThemeManager.Changed+=Changed;MouseWheel+=Wheel;MouseMove+=Move;MouseClick+=Click;
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    private void Wheel(object? s,MouseEventArgs e)
    {
        if(!EnableZoom||series.Length==0)return;int total=series.Max(x=>x.Points.Count);if(total<3)return;
        int current=viewCount<=0?total:viewCount;int next=e.Delta>0?Math.Max(2,(int)Math.Round(current*.8)):Math.Min(total,(int)Math.Ceiling(current*1.25));if(next==current)return;
        double ratio=Width<=0?.5:Math.Clamp((double)e.X/Width,0,1);int anchor=viewStart+(int)Math.Round(current*ratio);viewStart=Math.Clamp(anchor-(int)Math.Round(next*ratio),0,Math.Max(0,total-next));viewCount=next;Invalidate();
    }
    private void Move(object? s,MouseEventArgs e)
    {
        if(e.Location==lastMouse)return;lastMouse=e.Location;var hit=HitTest(e.Location);
        if(hit is null){toolTip.SetToolTip(this,null);Cursor=Cursors.Default;return;}
        Cursor=Cursors.Hand;toolTip.SetToolTip(this,$"{hit.Series}\n{hit.Point.Label}: {hit.Point.Value:G}");PointHovered?.Invoke(this,new(hit));
    }
    private void Click(object? s,MouseEventArgs e){if(e.Button==MouseButtons.Left&&HitTest(e.Location) is RTChartHit hit)PointClicked?.Invoke(this,new(hit));}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);hitRegions.Clear();var t=RTThemeManager.Current;var g=e.Graphics;g.Clear(t.Surface);g.SmoothingMode=SmoothingMode.AntiAlias;
        if(series.Length==0||series.All(s=>s.Points.Count==0)){TextRenderer.DrawText(g,"No data",Font,ClientRectangle,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        var visible=VisibleSeries();int legendWidth=showLegend&&series.Length>1?120:0;int titleHeight=string.IsNullOrEmpty(title)?0:30;int axisBottom=string.IsNullOrEmpty(xAxisTitle)?0:20;int axisLeft=string.IsNullOrEmpty(yAxisTitle)?0:18;
        if(titleHeight>0)TextRenderer.DrawText(g,title,Font,new Rectangle(12,4,Width-24,26),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        var plot=new Rectangle(52+axisLeft,12+titleHeight,Width-66-legendWidth-axisLeft,Height-48-titleHeight-axisBottom);if(plot.Width<30||plot.Height<30)return;
        if(kind is RTChartKind.Pie or RTChartKind.Doughnut){DrawPie(g,plot,t,visible.FirstOrDefault()??series[0]);DrawLegend(g,t);return;}
        var all=visible.SelectMany(s=>s.Points).ToArray();if(all.Length==0)return;
        double min,max;
        if(kind==RTChartKind.StackedBar)
        {
            int n=visible.Max(s=>s.Points.Count);double minStack=0,maxStack=0;
            for(int i=0;i<n;i++){double pos=0,neg=0;foreach(var s in visible)if(i<s.Points.Count){double v=s.Points[i].Value;if(v>=0)pos+=v;else neg+=v;}maxStack=Math.Max(maxStack,pos);minStack=Math.Min(minStack,neg);}
            min=minStack;max=maxStack;
        }
        else{min=Math.Min(0,all.Min(x=>x.Value));max=Math.Max(0,all.Max(x=>x.Value));}
        if(min==max)max=min+1;
        float Y(double y)=>(float)(plot.Bottom-(y-min)/(max-min)*plot.Height);
        using var axis=new Pen(t.Border);for(int i=0;i<=4;i++){double v=min+(max-min)*i/4;float y=Y(v);g.DrawLine(axis,plot.Left,y,plot.Right,y);TextRenderer.DrawText(g,v.ToString("G3"),Font,new Rectangle(0,(int)y-9,48,18),t.Text,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);}
        var labels=visible.OrderByDescending(x=>x.Points.Count).First().Points.Select(x=>x.Label).ToArray();int count=Math.Max(1,labels.Length);float step=(float)plot.Width/count;
        var positiveStack=new double[count];var negativeStack=new double[count];
        for(int si=0;si<visible.Length;si++)
        {
            var s=visible[si];int originalSeries=Array.FindIndex(series,x=>x.Name==s.Name);var color=s.Color??ColorFromIndex(originalSeries<0?si:originalSeries,t.Accent);using var pen=new Pen(color,2);using var brush=new SolidBrush(color);
            var coords=s.Points.Select((v,i)=>new PointF(plot.Left+step*(i+.5f),Y(v.Value))).ToArray();
            if(kind==RTChartKind.Area&&coords.Length>1){using var area=new SolidBrush(Color.FromArgb(48,color));g.FillPolygon(area,new[]{new PointF(coords[0].X,Y(0))}.Concat(coords).Append(new PointF(coords[^1].X,Y(0))).ToArray());}
            if((kind==RTChartKind.Line||kind==RTChartKind.Area)&&coords.Length>1)g.DrawLines(pen,coords);
            for(int i=0;i<coords.Length;i++)
            {
                var pt=coords[i];RectangleF hit;
                if(kind==RTChartKind.Bar){float bw=Math.Max(2,step*.72f/visible.Length);float x=plot.Left+step*i+step*.14f+bw*si;var r=new RectangleF(x,Math.Min(pt.Y,Y(0)),bw,Math.Max(1,Math.Abs(Y(0)-pt.Y)));g.FillRectangle(brush,r);hit=RectangleF.Inflate(r,3,3);}
                else if(kind==RTChartKind.StackedBar)
                {
                    double value=s.Points[i].Value;double from=value>=0?positiveStack[i]:negativeStack[i];double to=from+value;if(value>=0)positiveStack[i]=to;else negativeStack[i]=to;
                    float bw=Math.Max(3,step*.68f),x=plot.Left+step*i+step*.16f;var r=new RectangleF(x,Math.Min(Y(from),Y(to)),bw,Math.Max(1,Math.Abs(Y(from)-Y(to))));g.FillRectangle(brush,r);hit=RectangleF.Inflate(r,3,3);
                }
                else if(kind==RTChartKind.HorizontalBar){float row=Math.Max(8,(float)plot.Height/count);float bh=Math.Max(3,row*.65f/visible.Length);float zero=plot.Left+(float)((0-min)/(max-min)*plot.Width);float x=(float)(plot.Left+(s.Points[i].Value-min)/(max-min)*plot.Width);var r=new RectangleF(Math.Min(zero,x),plot.Top+i*row+row*.15f+bh*si,Math.Max(1,Math.Abs(x-zero)),bh);g.FillRectangle(brush,r);hit=RectangleF.Inflate(r,3,3);}
                else{g.FillEllipse(brush,pt.X-3,pt.Y-3,6,6);hit=new RectangleF(pt.X-7,pt.Y-7,14,14);}
                int pointIndex=viewStart+i;hitRegions.Add((hit,new(s.Name,originalSeries,pointIndex,s.Points[i])));
            }
        }
        if(kind!=RTChartKind.HorizontalBar&&step>=42)for(int i=0;i<labels.Length;i++)TextRenderer.DrawText(g,labels[i],Font,new Rectangle((int)(plot.Left+i*step),plot.Bottom+4,(int)step,24),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);
        if(!string.IsNullOrEmpty(xAxisTitle))TextRenderer.DrawText(g,xAxisTitle,Font,new Rectangle(plot.Left,Height-20,plot.Width,18),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        if(!string.IsNullOrEmpty(yAxisTitle)){var state=g.Save();g.TranslateTransform(14,plot.Top+plot.Height/2f);g.RotateTransform(-90);TextRenderer.DrawText(g,yAxisTitle,Font,new Rectangle(-plot.Height/2,-9,plot.Height,18),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);g.Restore(state);}
        if(ShowPointValues)foreach(var region in hitRegions){var h=region.Hit;TextRenderer.DrawText(g,h.Point.Value.ToString("G4"),Font,Rectangle.Round(new RectangleF(region.Bounds.X-18,region.Bounds.Y-16,region.Bounds.Width+36,14)),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);}
        DrawLegend(g,t);
    }
    private RTChartSeries[] VisibleSeries()
    {
        int total=series.Length==0?0:series.Max(x=>x.Points.Count);int count=viewCount<=0?total:Math.Min(viewCount,total);int start=Math.Clamp(viewStart,0,Math.Max(0,total-count));
        return series.Select(s=>s with{Points=s.Points.Skip(start).Take(count).ToArray()}).ToArray();
    }
    private void DrawPie(Graphics g,Rectangle plot,RTTheme t,RTChartSeries current)
    {
        var points=current.Points;double total=points.Where(x=>x.Value>0).Sum(x=>x.Value);if(total<=0)return;float startAngle=-90;int d=Math.Min(plot.Width,plot.Height);var pie=new Rectangle(plot.X+(plot.Width-d)/2,plot.Y,d,d);
        for(int i=0;i<points.Count;i++){if(points[i].Value<=0)continue;float sweep=(float)(points[i].Value/total*360);using var b=new SolidBrush(ColorFromIndex(i,t.Accent));g.FillPie(b,pie,startAngle,sweep);var mid=(startAngle+sweep/2)*Math.PI/180;var center=new PointF(pie.X+d/2f+(float)Math.Cos(mid)*d*.32f,pie.Y+d/2f+(float)Math.Sin(mid)*d*.32f);hitRegions.Add((new RectangleF(center.X-18,center.Y-18,36,36),new(current.Name,0,viewStart+i,points[i])));startAngle+=sweep;}
        if(kind==RTChartKind.Doughnut){int inner=(int)(d*.52);using var hole=new SolidBrush(t.Surface);g.FillEllipse(hole,pie.X+(d-inner)/2,pie.Y+(d-inner)/2,inner,inner);}
    }
    private void DrawLegend(Graphics g,RTTheme t){if(!showLegend||series.Length<=1)return;int x=Width-112,y=18;for(int i=0;i<series.Length;i++,y+=24){var color=series[i].Color??ColorFromIndex(i,t.Accent);using var b=new SolidBrush(color);g.FillRectangle(b,x,y+4,12,12);TextRenderer.DrawText(g,series[i].Name,Font,new Rectangle(x+18,y,88,22),t.Text,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);}}
    private static Color ColorFromIndex(int i,Color accent){Color[] palette={accent,Color.MediumPurple,Color.SeaGreen,Color.Goldenrod,Color.IndianRed,Color.Teal,Color.DeepSkyBlue,Color.Coral};return palette[Math.Abs(i)%palette.Length];}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;toolTip.Dispose();}base.Dispose(disposing);}
}