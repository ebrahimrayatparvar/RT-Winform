using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public enum RTProgressStyle{Determinate,Marquee}
public class RTProgressBar:Control
{
    private readonly System.Windows.Forms.Timer timer=new(){Interval=30};
    private int minimum,maximum=100,value,marquee;
    private RTProgressStyle style;
    [DefaultValue(0)]public int Minimum{get=>minimum;set{if(value>=maximum)throw new ArgumentOutOfRangeException(nameof(value));minimum=value;Value=Math.Clamp(Value,minimum,maximum);Invalidate();}}
    [DefaultValue(100)]public int Maximum{get=>maximum;set{if(value<=minimum)throw new ArgumentOutOfRangeException(nameof(value));maximum=value;Value=Math.Clamp(Value,minimum,maximum);Invalidate();}}
    [DefaultValue(0)]public int Value{get=>value;set{int next=Math.Clamp(value,minimum,maximum);if(this.value==next)return;this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(RTProgressStyle.Determinate)]public RTProgressStyle Style{get=>style;set{if(style==value)return;style=value;UpdateTimer();Invalidate();}}
    [DefaultValue(false)]public bool ShowText{get;set;}
    [DefaultValue(8)]public int CornerRadius{get;set;}=8;
    public event EventHandler? ValueChanged;
    public RTProgressBar(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);Size=new Size(180,22);timer.Tick+=(_,_)=>{marquee=(marquee+4)%Math.Max(1,Width+60);if(Style==RTProgressStyle.Marquee)Invalidate();};RTThemeManager.Changed+=ThemeChanged;}
    private void ThemeChanged(object? s,EventArgs e)=>Invalidate();
    private void UpdateTimer(){if(style==RTProgressStyle.Marquee&&Visible&&IsHandleCreated)timer.Start();else timer.Stop();}
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);UpdateTimer();}
    protected override void OnHandleDestroyed(EventArgs e){timer.Stop();base.OnHandleDestroyed(e);}
    protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(timer is not null)UpdateTimer();}
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<1||rect.Height<1)return;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        RTRenderer.Fill(e.Graphics,rect,LogicalToDeviceUnits(CornerRadius),p.SurfaceAlt,p.SurfaceAlt);
        if(Style==RTProgressStyle.Determinate){double ratio=(double)(Value-Minimum)/(Maximum-Minimum);int w=(int)Math.Round(rect.Width*ratio);if(w>0){var fill=RightToLeft==RightToLeft.Yes?new Rectangle(rect.Right-w,rect.Top,w,rect.Height):new Rectangle(rect.Left,rect.Top,w,rect.Height);RTRenderer.Fill(e.Graphics,fill,LogicalToDeviceUnits(CornerRadius),t.Accent,t.Accent);}}
        else{int w=Math.Max(30,rect.Width/4);int x=rect.Left+marquee-w;if(x<rect.Right&&x+w>rect.Left){var fill=Rectangle.Intersect(rect,new Rectangle(x,rect.Top,w,rect.Height));if(fill.Width>0)RTRenderer.Fill(e.Graphics,fill,LogicalToDeviceUnits(CornerRadius),t.Accent,t.Accent);}}
        if(ShowText&&Style==RTProgressStyle.Determinate){int percent=(int)Math.Round((double)(Value-Minimum)/(Maximum-Minimum)*100);TextRenderer.DrawText(e.Graphics,percent+"%",Font,rect,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
    }
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;timer.Stop();timer.Dispose();}base.Dispose(disposing);}
}