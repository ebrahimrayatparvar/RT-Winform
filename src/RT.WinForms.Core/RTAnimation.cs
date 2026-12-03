using System.Diagnostics;
namespace RT.WinForms.Core;
internal static class RTAnimationScheduler
{
    [ThreadStatic]private static State? current;
    internal static void Add(RTAnimation animation)=>(current??=new State()).Add(animation);
    internal static void Remove(RTAnimation animation)=>current?.Remove(animation);
    private sealed class State
    {
        private readonly System.Windows.Forms.Timer timer=new(){Interval=16};
        private readonly HashSet<RTAnimation> animations=new();
        public State(){timer.Tick+=(_,_)=>Tick();}
        public void Add(RTAnimation animation){animations.Add(animation);if(!timer.Enabled)timer.Start();}
        public void Remove(RTAnimation animation){animations.Remove(animation);if(animations.Count==0)timer.Stop();}
        private void Tick(){foreach(var animation in animations.ToArray())animation.Advance();if(animations.Count==0)timer.Stop();}
    }
}
public sealed class RTAnimation:IDisposable
{
    private readonly Stopwatch clock=new();
    private Action<double>? update;
    private double duration;
    private bool scheduled,disposed;
    public void Start(TimeSpan length,Action<double> callback)
    {
        ObjectDisposedException.ThrowIf(disposed,this);ArgumentNullException.ThrowIfNull(callback);Stop();duration=length.TotalMilliseconds;
        if(duration<=0){callback(1);return;}update=callback;clock.Restart();callback(0);scheduled=true;RTAnimationScheduler.Add(this);
    }
    internal void Advance()
    {
        var callback=update;if(callback is null)return;double raw=Math.Clamp(clock.Elapsed.TotalMilliseconds/duration,0,1);double eased=1-Math.Pow(1-raw,3);
        if(raw>=1){callback(1);Stop();return;}callback(eased);
    }
    public void Stop(){if(scheduled){scheduled=false;RTAnimationScheduler.Remove(this);}clock.Stop();update=null;}
    public void Dispose(){if(disposed)return;disposed=true;Stop();}
}
