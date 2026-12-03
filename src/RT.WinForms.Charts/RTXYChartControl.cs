using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;

public sealed record RTXYPoint(double X,double Y,string? Label=null);
public sealed record RTXYSeries(string Name,IReadOnlyList<RTXYPoint> Points,Color? Color=null);
public sealed record RTXYHit(string Series,int SeriesIndex,int PointIndex,RTXYPoint Point);
public sealed class RTXYHitEventArgs:EventArgs{public RTXYHit Hit{get;}public RTXYHitEventArgs(RTXYHit hit)=>Hit=hit;}

public class RTXYChartControl:Control
{
    private RTXYSeries[] series=Array.Empty<RTXYSeries>();
    private readonly List<(RectangleF Bounds,RTXYHit Hit)> hits=new();
    private readonly ToolTip tooltip=new();
    private double? viewMinX,viewMaxX;
    private string title=string.Empty,xAxisTitle=string.Empty,yAxisTitle=string.Empty;
    [DefaultValue(2000)]public int MaxRenderPoints{get;set;}=2000;
    [DefaultValue(true)]public bool ShowLegend{get;set;}=true;
    [DefaultValue(true)]public bool EnableZoom{get;set;}=true;
    [DefaultValue("")]public string Title{get=>title;set{title=value??string.Empty;Invalidate();}}
    [DefaultValue("")]public string XAxisTitle{get=>xAxisTitle;set{xAxisTitle=value??string.Empty;Invalidate();}}
    [DefaultValue("")]public string YAxisTitle{get=>yAxisTitle;set{yAxisTitle=value??string.Empty;Invalidate();}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<double,string>? XFormatter{get;set;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<double,string>? YFormatter{get;set;}
    public event EventHandler<RTXYHitEventArgs>? PointClicked;
    public RTXYChartControl()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        Size=new Size(520,280);TabStop=true;MouseWheel+=Wheel;MouseMove+=Move;MouseClick+=Click;RTThemeManager.Changed+=ThemeChanged;
    }
    public void SetSeries(IEnumerable<RTXYSeries> values)
    {
        ArgumentNullException.ThrowIfNull(values);var copy=values.Select(s=>s with{Points=s.Points.OrderBy(p=>p.X).ToArray()}).ToArray();
        if(copy.Any(s=>s.Points.Any(p=>!double.IsFinite(p.X)||!double.IsFinite(p.Y))))throw new ArgumentException("XY values must be finite.");
        series=copy;ResetZoom();
    }
    public void AppendPoint(string seriesName,RTXYPoint point,int maximumPoints=0)
    {
        if(!double.IsFinite(point.X)||!double.IsFinite(point.Y))throw new ArgumentException("XY values must be finite.",nameof(point));
        int i=Array.FindIndex(series,s=>s.Name==seriesName);if(i<0)throw new ArgumentException("Unknown series.",nameof(seriesName));
        var list=series[i].Points.Append(point).OrderBy(p=>p.X).ToList();if(maximumPoints>0&&list.Count>maximumPoints)list.RemoveRange(0,list.Count-maximumPoints);
        series[i]=series[i] with{Points=list.ToArray()};Invalidate();
    }
    public void SetXRange(double min,double max){if(!double.IsFinite(min)||!double.IsFinite(max)||min>=max)throw new ArgumentException("Invalid range.");viewMinX=min;viewMaxX=max;Invalidate();}
    public void ResetZoom(){viewMinX=null;viewMaxX=null;Invalidate();}
    public RTXYHit? HitTest(Point point){for(int i=hits.Count-1;i>=0;i--)if(hits[i].Bounds.Contains(point))return hits[i].Hit;return null;}
    private (double Min,double Max) FullX()
    {
        var all=series.SelectMany(s=>s.Points).ToArray();if(all.Length==0)return(0,1);double min=all.Min(p=>p.X),max=all.Max(p=>p.X);if(min==max)max=min+1;return(min,max);
    }
    private void Wheel(object? s,MouseEventArgs e)
    {
        if(!EnableZoom||series.Length==0)return;var full=FullX();double min=viewMinX??full.Min,max=viewMaxX??full.Max,span=max-min;if(span<=0)return;
        double factor=e.Delta>0?.8:1.25,anchor=min+span*Math.Clamp((double)(e.X-52)/Math.Max(1,Width-90),0,1),next=span*factor;
        next=Math.Clamp(next,(full.Max-full.Min)/1000d,full.Max-full.Min);double left=anchor-(anchor-min)/span*next;left=Math.Clamp(left,full.Min,full.Max-next);viewMinX=left;viewMaxX=left+next;Invalidate();
    }
    private void Move(object? s,MouseEventArgs e){var hit=HitTest(e.Location);Cursor=hit is null?Cursors.Default:Cursors.Hand;tooltip.SetToolTip(this,hit is null?null:$"{hit.Series}\nX: {FormatX(hit.Point.X)}\nY: {FormatY(hit.Point.Y)}");}
    private void Click(object? s,MouseEventArgs e){if(e.Button==MouseButtons.Left&&HitTest(e.Location) is RTXYHit hit)PointClicked?.Invoke(this,new(hit));}
    private void ThemeChanged(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);hits.Clear();var t=RTThemeManager.Current;e.Graphics.Clear(t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        if(series.Length==0||series.All(s=>s.Points.Count==0)){TextRenderer.DrawText(e.Graphics,"No data",Font,ClientRectangle,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        int legendWidth=ShowLegend&&series.Length>1?120:0;int titleHeight=string.IsNullOrEmpty(title)?0:30;int bottom=string.IsNullOrEmpty(xAxisTitle)?0:20;int left=string.IsNullOrEmpty(yAxisTitle)?0:18;
        if(titleHeight>0)TextRenderer.DrawText(e.Graphics,title,Font,new Rectangle(12,4,Width-24,26),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        var plot=new Rectangle(58+left,14+titleHeight,Width-76-legendWidth-left,Height-54-titleHeight-bottom);if(plot.Width<30||plot.Height<30)return;
        var full=FullX();double minX=viewMinX??full.Min,maxX=viewMaxX??full.Max;
        var visible=series.Select(s=>s with{Points=Decimate(s.Points.Where(p=>p.X>=minX&&p.X<=maxX).ToArray(),MaxRenderPoints)}).ToArray();
        var yp=visible.SelectMany(s=>s.Points).ToArray();if(yp.Length==0)return;double minY=Math.Min(0,yp.Min(p=>p.Y)),maxY=Math.Max(0,yp.Max(p=>p.Y));if(minY==maxY)maxY=minY+1;
        float X(double x)=>(float)(plot.Left+(x-minX)/(maxX-minX)*plot.Width);float Y(double y)=>(float)(plot.Bottom-(y-minY)/(maxY-minY)*plot.Height);
        using var gridPen=new Pen(t.Border);
        for(int i=0;i<=5;i++){double x=minX+(maxX-minX)*i/5f;float px=X(x);e.Graphics.DrawLine(gridPen,px,plot.Top,px,plot.Bottom);TextRenderer.DrawText(e.Graphics,FormatX(x),Font,new Rectangle((int)px-45,plot.Bottom+5,90,20),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis);}
        for(int i=0;i<=4;i++){double y=minY+(maxY-minY)*i/4f;float py=Y(y);e.Graphics.DrawLine(gridPen,plot.Left,py,plot.Right,py);TextRenderer.DrawText(e.Graphics,FormatY(y),Font,new Rectangle(0,(int)py-9,54,18),t.Text,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);}
        for(int si=0;si<visible.Length;si++)
        {
            var s=visible[si];var color=s.Color??Palette(si,t.Accent);using var pen=new Pen(color,2);using var brush=new SolidBrush(color);
            var points=s.Points.Select(p=>new PointF(X(p.X),Y(p.Y))).ToArray();if(points.Length>1)e.Graphics.DrawLines(pen,points);
            for(int i=0;i<points.Length;i++){var pt=points[i];e.Graphics.FillEllipse(brush,pt.X-2.5f,pt.Y-2.5f,5,5);int original=FindOriginalIndex(series[si].Points,s.Points[i]);hits.Add((new RectangleF(pt.X-7,pt.Y-7,14,14),new(s.Name,si,original,s.Points[i])));}
        }
        if(!string.IsNullOrEmpty(xAxisTitle))TextRenderer.DrawText(e.Graphics,xAxisTitle,Font,new Rectangle(plot.Left,Height-20,plot.Width,18),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        if(!string.IsNullOrEmpty(yAxisTitle)){var state=e.Graphics.Save();e.Graphics.TranslateTransform(14,plot.Top+plot.Height/2f);e.Graphics.RotateTransform(-90);TextRenderer.DrawText(e.Graphics,yAxisTitle,Font,new Rectangle(-plot.Height/2,-9,plot.Height,18),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);e.Graphics.Restore(state);}
        if(ShowLegend&&series.Length>1){int x=Width-112,y=18+titleHeight;for(int i=0;i<series.Length;i++,y+=24){var color=series[i].Color??Palette(i,t.Accent);using var b=new SolidBrush(color);e.Graphics.FillRectangle(b,x,y+4,12,12);TextRenderer.DrawText(e.Graphics,series[i].Name,Font,new Rectangle(x+18,y,88,22),t.Text,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);}}
    }
    private static IReadOnlyList<RTXYPoint> Decimate(IReadOnlyList<RTXYPoint> points,int limit)
    {
        if(limit<=0||points.Count<=limit)return points;if(limit<3)return new[]{points[0],points[^1]};
        int buckets=limit-2;var result=new List<RTXYPoint>(limit){points[0]};double step=(double)(points.Count-2)/buckets;
        for(int b=0;b<buckets;b++){int start=1+(int)Math.Floor(b*step),end=Math.Min(points.Count-1,1+(int)Math.Floor((b+1)*step));if(end<=start)end=Math.Min(points.Count-1,start+1);var slice=points.Skip(start).Take(end-start).ToArray();if(slice.Length>0)result.Add(slice.OrderByDescending(p=>Math.Abs(p.Y)).First());}
        result.Add(points[^1]);return result;
    }
    private static int FindOriginalIndex(IReadOnlyList<RTXYPoint> points,RTXYPoint point){for(int i=0;i<points.Count;i++)if(ReferenceEquals(points[i],point)||points[i]==point)return i;return -1;}
    private string FormatX(double v)=>XFormatter?.Invoke(v)??v.ToString("G5");private string FormatY(double v)=>YFormatter?.Invoke(v)??v.ToString("G5");
    private static Color Palette(int i,Color accent){Color[] p={accent,Color.MediumPurple,Color.SeaGreen,Color.Goldenrod,Color.IndianRed,Color.Teal,Color.DeepSkyBlue,Color.Coral};return p[Math.Abs(i)%p.Length];}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;tooltip.Dispose();}base.Dispose(disposing);}
}
