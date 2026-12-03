using System.Diagnostics;
namespace RT.WinForms.Core;
// Per-instance UI timer; stop releases the active callback.
public sealed class RTAnimation : IDisposable
{
    private readonly System.Windows.Forms.Timer timer=new(){Interval=16};
    private readonly Stopwatch clock=new();
    private Action<double>? update;
    private double duration;
    public RTAnimation(){timer.Tick+=Tick;}
    public void Start(TimeSpan length,Action<double> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);Stop();
        duration=length.TotalMilliseconds;
        if(duration<=0){callback(1);return;}
        update=callback;clock.Restart();callback(0);if(update is not null)timer.Start();
    }
    private void Tick(object? s,EventArgs e)
    {
        var callback=update;if(callback is null)return;
        double p=Math.Clamp(clock.Elapsed.TotalMilliseconds/duration,0,1);
        if(p>=1)Stop();
        callback(1-Math.Pow(1-p,3));
    }
    public void Stop(){timer.Stop();clock.Stop();update=null;}
    public void Dispose(){Stop();timer.Dispose();}
}