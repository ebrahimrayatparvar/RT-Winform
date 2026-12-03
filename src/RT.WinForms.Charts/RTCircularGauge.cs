using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;

public sealed record RTGaugeRange(double Start,double End,Color Color);
[DefaultEvent(nameof(ValueChanged))]
public class RTCircularGauge:Control
{
    private double minimum,maximum=100,value;
    private RTGaugeRange[] ranges=Array.Empty<RTGaugeRange>();
    [DefaultValue(0d)]public double Minimum{get=>minimum;set{if(!double.IsFinite(value)||value>=maximum)throw new ArgumentOutOfRangeException(nameof(value));minimum=value;Value=Math.Max(this.value,value);Invalidate();}}
    [DefaultValue(100d)]public double Maximum{get=>maximum;set{if(!double.IsFinite(value)||value<=minimum)throw new ArgumentOutOfRangeException(nameof(value));maximum=value;Value=Math.Min(this.value,value);Invalidate();}}
    [DefaultValue(0d)]public double Value{get=>value;set{if(!double.IsFinite(value))throw new ArgumentOutOfRangeException(nameof(value));double next=Math.Clamp(value,minimum,maximum);if(Math.Abs(this.value-next)<double.Epsilon)return;this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(135f)]public float StartAngle{get;set;}=135;
    [DefaultValue(270f)]public float SweepAngle{get;set;}=270;
    [DefaultValue(12)]public int Thickness{get;set;}=12;
    [DefaultValue(true)]public bool ShowValue{get;set;}=true;
    public event EventHandler? ValueChanged;
    public RTCircularGauge(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(180,180);RTThemeManager.Changed+=Changed;}
    public void SetRanges(IEnumerable<RTGaugeRange>? values)
    {
        ranges=values?.ToArray()??Array.Empty<RTGaugeRange>();
        if(ranges.Any(x=>!double.IsFinite(x.Start)||!double.IsFinite(x.End)||x.End<x.Start))throw new ArgumentException("Invalid gauge range.");Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(BackColor==Color.Transparent?Parent?.BackColor??t.Surface:BackColor);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int pad=Math.Max(8,LogicalToDeviceUnits(Thickness));var r=Rectangle.Inflate(ClientRectangle,-pad,-pad);int d=Math.Min(r.Width,r.Height);r=new Rectangle(r.X+(r.Width-d)/2,r.Y+(r.Height-d)/2,d,d);if(d<=8)return;
        int width=Math.Max(2,LogicalToDeviceUnits(Thickness));using(var track=new Pen(t.Border,width){StartCap=LineCap.Round,EndCap=LineCap.Round})e.Graphics.DrawArc(track,r,StartAngle,SweepAngle);
        foreach(var range in ranges)
        {
            double from=Math.Clamp((range.Start-minimum)/(maximum-minimum),0,1),to=Math.Clamp((range.End-minimum)/(maximum-minimum),0,1);if(to<=from)continue;
            using var pen=new Pen(range.Color,width){StartCap=LineCap.Round,EndCap=LineCap.Round};e.Graphics.DrawArc(pen,r,StartAngle+(float)(SweepAngle*from),(float)(SweepAngle*(to-from)));
        }
        double ratio=(value-minimum)/(maximum-minimum);using(var pen=new Pen(t.Accent,width){StartCap=LineCap.Round,EndCap=LineCap.Round})e.Graphics.DrawArc(pen,r,StartAngle,(float)(SweepAngle*ratio));
        if(ShowValue){var valueRect=new Rectangle(r.Left+r.Width/5,r.Top+r.Height/3,r.Width*3/5,r.Height/3);using var font=new Font(Font.FontFamily,Math.Max(Font.Size,16),FontStyle.Bold);TextRenderer.DrawText(e.Graphics,value.ToString("G4"),font,valueRect,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}