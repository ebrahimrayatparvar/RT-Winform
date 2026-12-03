using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTFlyoutPanel:RTPanel
{
    private readonly RTAnimation animation=new();
    private bool open=true;
    private DockStyle side=DockStyle.Right;
    private int expandedSize=320;
    [DefaultValue(DockStyle.Right)]public DockStyle FlyoutSide{get=>side;set{if(value is not (DockStyle.Left or DockStyle.Right or DockStyle.Top or DockStyle.Bottom))throw new ArgumentException("Flyout side must be Left, Right, Top or Bottom.");side=value;Dock=value;ApplySize(open?expandedSize:0);}}
    [DefaultValue(320)]public int ExpandedSize{get=>expandedSize;set{expandedSize=Math.Clamp(value,60,2000);if(open)ApplySize(expandedSize);}}
    [DefaultValue(180)]public int AnimationMilliseconds{get;set;}=180;
    [Browsable(false)]public bool IsOpen=>open;
    public event EventHandler? Opened;
    public event EventHandler? Closed;

    public RTFlyoutPanel()
    {
        Dock=side;Width=expandedSize;Padding=new Padding(12);RTThemeManager.Changed+=ThemeChanged;
    }

    public void Open(bool animate=true)
    {
        if(open&&Visible)return;open=true;Visible=true;AnimateTo(expandedSize,animate,()=>Opened?.Invoke(this,EventArgs.Empty));
    }
    public void Close(bool animate=true)
    {
        if(!open&&!Visible)return;open=false;AnimateTo(0,animate,()=>{Visible=false;Closed?.Invoke(this,EventArgs.Empty);});
    }
    public void Toggle(bool animate=true){if(open)Close(animate);else Open(animate);}

    private void AnimateTo(int target,bool animate,Action completed)
    {
        animation.Stop();int start=CurrentSize();if(!animate||AnimationMilliseconds<=0){ApplySize(target);completed();return;}
        animation.Start(TimeSpan.FromMilliseconds(AnimationMilliseconds),p=>{ApplySize((int)Math.Round(start+(target-start)*p));if(p>=1)completed();});
    }
    private int CurrentSize()=>side is DockStyle.Left or DockStyle.Right?Width:Height;
    private void ApplySize(int value){if(side is DockStyle.Left or DockStyle.Right)Width=Math.Max(0,value);else Height=Math.Max(0,value);Parent?.PerformLayout();}
    private void ThemeChanged(object? s,EventArgs e)=>Invalidate(true);
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;animation.Dispose();}base.Dispose(disposing);}
}