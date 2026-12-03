using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public enum RTCollapsibleSplitPanel{None,Panel1,Panel2}

public class RTSplitContainer:SplitContainer
{
    private Color splitterColor=Color.Empty;
    private int previousDistance=-1;

    [DefaultValue(typeof(Color),"Empty")]public Color SplitterColor{get=>splitterColor;set{splitterColor=value;Invalidate();}}
    [DefaultValue(true)]public bool ShowGrip{get;set;}=true;
    [DefaultValue(RTCollapsibleSplitPanel.None)]public RTCollapsibleSplitPanel CollapsiblePanel{get;set;}
    [DefaultValue(true)]public bool DoubleClickToCollapse{get;set;}=true;

    public event EventHandler? CollapseStateChanged;

    public RTSplitContainer()
    {
        SplitterWidth=6;Panel1MinSize=20;Panel2MinSize=20;Paint+=PaintSplitter;
        DoubleClick+=(_,_)=>{if(DoubleClickToCollapse&&SplitterRectangle.Contains(PointToClient(MousePosition)))ToggleCollapsed();};
        ApplyTheme();RTThemeManager.Changed+=ThemeChanged;
    }

    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Panel1.BackColor=t.Surface;Panel2.BackColor=t.Surface;Invalidate();}

    [Browsable(false)]public bool IsCollapsed=>CollapsiblePanel switch{RTCollapsibleSplitPanel.Panel1=>Panel1Collapsed,RTCollapsibleSplitPanel.Panel2=>Panel2Collapsed,_=>false};

    public void ToggleCollapsed()
    {
        if(CollapsiblePanel==RTCollapsibleSplitPanel.None)return;
        if(IsCollapsed)ExpandPanel();else CollapsePanel();
    }

    public void CollapsePanel()
    {
        if(CollapsiblePanel==RTCollapsibleSplitPanel.None||IsCollapsed)return;
        previousDistance=SplitterDistance;
        if(CollapsiblePanel==RTCollapsibleSplitPanel.Panel1)Panel1Collapsed=true;else Panel2Collapsed=true;
        CollapseStateChanged?.Invoke(this,EventArgs.Empty);
    }

    public void ExpandPanel()
    {
        if(CollapsiblePanel==RTCollapsibleSplitPanel.None||!IsCollapsed)return;
        if(CollapsiblePanel==RTCollapsibleSplitPanel.Panel1)Panel1Collapsed=false;else Panel2Collapsed=false;
        if(previousDistance>=0)
        {
            int max=Orientation==Orientation.Vertical?Math.Max(Panel1MinSize,Width-Panel2MinSize-SplitterWidth):Math.Max(Panel1MinSize,Height-Panel2MinSize-SplitterWidth);
            SplitterDistance=Math.Clamp(previousDistance,Panel1MinSize,max);
        }
        CollapseStateChanged?.Invoke(this,EventArgs.Empty);
    }

    private void PaintSplitter(object? s,PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var rect=SplitterRectangle;using var b=new SolidBrush(splitterColor.IsEmpty?t.Border:splitterColor);e.Graphics.FillRectangle(b,rect);if(!ShowGrip)return;
        using var grip=new SolidBrush(RTThemeManager.Profile.Palette.MutedText);
        if(Orientation==Orientation.Vertical){int x=rect.Left+rect.Width/2;for(int y=rect.Top+rect.Height/2-8;y<=rect.Top+rect.Height/2+8;y+=4)e.Graphics.FillEllipse(grip,x-1,y-1,3,3);}
        else{int y=rect.Top+rect.Height/2;for(int x=rect.Left+rect.Width/2-8;x<=rect.Left+rect.Width/2+8;x+=4)e.Graphics.FillEllipse(grip,x-1,y-1,3,3);}
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}