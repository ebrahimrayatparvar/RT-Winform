using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;

public enum RTSparklineKind{Line,Area,Bar,WinLoss}
public class RTSparklineControl:Control
{
    private double[] values=Array.Empty<double>();
    private RTSparklineKind kind;
    [DefaultValue(RTSparklineKind.Line)]public RTSparklineKind Kind{get=>kind;set{kind=value;Invalidate();}}
    [DefaultValue(true)]public bool ShowZeroLine{get;set;}=true;
    [DefaultValue(500)]public int MaxPoints{get;set;}=500;
    [Browsable(false)]public IReadOnlyList<double> Values=>values;
    public RTSparklineControl(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(180,56);RTThemeManager.Changed+=Changed;}
    public void SetValues(IEnumerable<double> source)
    {
        ArgumentNullException.ThrowIfNull(source);var list=source.Where(double.IsFinite).TakeLast(Math.Max(2,MaxPoints)).ToArray();values=list;Invalidate();
    }
    public void Append(double value)
    {
        if(!double.IsFinite(value))return;int limit=Math.Max(2,MaxPoints);
        if(values.Length<limit){Array.Resize(ref values,values.Length+1);values[^1]=value;}
        else{Array.Copy(values,1,values,0,values.Length-1);values[^1]=value;}Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(BackColor==Color.Transparent?Parent?.BackColor??t.Surface:BackColor);if(values.Length==0)return;
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var r=RectangleF.Inflate(ClientRectangle,-3,-3);if(r.Width<=2||r.Height<=2)return;
        double min=Math.Min(0,values.Min()),max=Math.Max(0,values.Max());if(Math.Abs(max-min)<double.Epsilon){max=min+1;}
        float X(int i)=>values.Length==1?r.Left+r.Width/2:r.Left+r.Width*i/(values.Length-1);
        float Y(double v)=>(float)(r.Bottom-(v-min)/(max-min)*r.Height);
        float zero=Y(0);
        if(ShowZeroLine&&min<0&&max>0){using var z=new Pen(t.Border);e.Graphics.DrawLine(z,r.Left,zero,r.Right,zero);}
        using var accent=new Pen(t.Accent,Math.Max(1,LogicalToDeviceUnits(2))){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
        using var fill=new SolidBrush(Color.FromArgb(48,t.Accent));
        if(kind is RTSparklineKind.Line or RTSparklineKind.Area)
        {
            var pts=values.Select((v,i)=>new PointF(X(i),Y(v))).ToArray();
            if(kind==RTSparklineKind.Area&&pts.Length>1){var poly=new[]{new PointF(pts[0].X,zero)}.Concat(pts).Append(new PointF(pts[^1].X,zero)).ToArray();e.Graphics.FillPolygon(fill,poly);}
            if(pts.Length>1)e.Graphics.DrawLines(accent,pts);else e.Graphics.FillEllipse(new SolidBrush(t.Accent),pts[0].X-2,pts[0].Y-2,4,4);
        }
        else
        {
            float step=r.Width/Math.Max(1,values.Length),bar=Math.Max(1,step*.65f);
            for(int i=0;i<values.Length;i++)
            {
                double v=kind==RTSparklineKind.WinLoss?Math.Sign(values[i]):values[i];float y=kind==RTSparklineKind.WinLoss?(v>=0?r.Top:r.Top+r.Height/2):Y(v);
                float h=kind==RTSparklineKind.WinLoss?r.Height/2:Math.Abs(zero-y);var rect=new RectangleF(r.Left+i*step+(step-bar)/2,Math.Min(y,zero),bar,Math.Max(1,h));
                using var b=new SolidBrush(values[i]>=0?t.Accent:p.Danger);e.Graphics.FillRectangle(b,rect);
            }
        }
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}