using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTLoadingIndicator:Control
{
    private readonly System.Windows.Forms.Timer timer=new(){Interval=50};
    private readonly System.Diagnostics.Stopwatch clock=new();
    private bool running;
    [DefaultValue(false)]public bool Running{get=>running;set{if(running==value)return;running=value;UpdateTimer();Invalidate();}}
    public RTLoadingIndicator(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(36,36);timer.Tick+=(_,_)=>Invalidate();RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    private void UpdateTimer(){if(running&&Visible&&IsHandleCreated){clock.Start();timer.Start();}else{timer.Stop();clock.Stop();}}
    protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);UpdateTimer();}
    protected override void OnHandleDestroyed(EventArgs e){timer.Stop();clock.Stop();base.OnHandleDestroyed(e);}
    protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);if(timer is not null)UpdateTimer();}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);if(!running)return;int d=Math.Min(Width,Height)-10;if(d<4)return;var rect=new Rectangle((Width-d)/2,(Height-d)/2,d,d);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var t=RTThemeManager.Current;using var track=new Pen(t.Border,3);using var pen=new Pen(t.Accent,3){StartCap=LineCap.Round,EndCap=LineCap.Round};e.Graphics.DrawEllipse(track,rect);e.Graphics.DrawArc(pen,rect,(float)(clock.Elapsed.TotalMilliseconds*.36%360),105);}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;timer.Stop();timer.Dispose();}base.Dispose(disposing);}
}