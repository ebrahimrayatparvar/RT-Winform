using System.ComponentModel;
using RT.WinForms.Controls;
namespace RT.WinForms.Navigation;
public class RTSideBar:RTFlowLayoutPanel
{
    public RTSideBar(){FlowDirection=FlowDirection.TopDown;WrapContents=false;AutoScroll=true;Width=210;Padding=new Padding(8);}
    public RTButton AddItem(string caption,Action action){ArgumentNullException.ThrowIfNull(action);var button=new RTButton{Text=caption,Width=Math.Max(80,ClientSize.Width-24),VisualStyle=RTButtonStyle.Flat,TextAlign=ContentAlignment.MiddleLeft};button.Click+=(_,_)=>action();Controls.Add(button);return button;}
}
public class RTRibbonControl:RTTabControl
{
    private readonly Dictionary<Keys,Action> shortcuts=new();
    private bool collapsed;
    [DefaultValue(false)]public bool Collapsed{get=>collapsed;set{collapsed=value;Height=value?34:150;Invalidate();}}
    public RTRibbonControl(){Height=150;Dock=DockStyle.Top;}
    public RTFlowLayoutPanel AddPage(string caption){var page=new TabPage(caption);var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(8),WrapContents=false};page.Controls.Add(flow);TabPages.Add(page);return flow;}
    public RTFlowLayoutPanel AddGroup(RTFlowLayoutPanel page,string caption)
    {
        var group=new RTGroupPanel{Text=caption,Width=260,Height=92,Padding=new Padding(6),Margin=new Padding(4)};var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};group.Controls.Add(flow);page.Controls.Add(group);return flow;
    }
    public RTButton AddCommand(RTFlowLayoutPanel page,string caption,Action action,Keys shortcut=Keys.None)
    {
        ArgumentNullException.ThrowIfNull(action);var button=new RTButton{Text=caption,Size=new Size(110,55),VisualStyle=RTButtonStyle.Flat};button.Click+=(_,_)=>action();page.Controls.Add(button);if(shortcut!=Keys.None)shortcuts[shortcut]=action;return button;
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(shortcuts.TryGetValue(keyData,out var action)){action();return true;}return base.ProcessCmdKey(ref msg,keyData);}
}
public class RTBreadcrumb:RTFlowLayoutPanel
{
    public RTBreadcrumb(){Height=40;WrapContents=false;AutoScroll=true;}
    public void SetPath(IEnumerable<(string Caption,Action? Action)> items)
    {
        while(Controls.Count>0)Controls[0].Dispose();bool first=true;
        foreach(var item in items){if(!first)Controls.Add(new RTLabel{Text="›",Margin=new Padding(3,10,3,0)});first=false;var action=item.Action;var b=new RTButton{Text=item.Caption,VisualStyle=RTButtonStyle.Flat,AutoSize=true};if(action is not null)b.Click+=(_,_)=>action();else b.Enabled=false;Controls.Add(b);}
    }
}
