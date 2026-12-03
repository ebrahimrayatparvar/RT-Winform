using System.ComponentModel;
using RT.WinForms.Controls;
namespace RT.WinForms.Navigation;
public class RTSideBar:RTFlowLayoutPanel
{
    private readonly List<(RTButton Button,string Caption,Action Action)> items=new();
    private int selected=-1;private bool collapsed;
    [DefaultValue(210)]public int ExpandedWidth{get;set;}=210;
    [DefaultValue(58)]public int CollapsedWidth{get;set;}=58;
    [DefaultValue(false)]public bool Collapsed{get=>collapsed;set{if(collapsed==value)return;collapsed=value;Width=value?CollapsedWidth:ExpandedWidth;UpdateItems();}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public int SelectedIndex{get=>selected;set{if(value< -1||value>=items.Count)throw new ArgumentOutOfRangeException(nameof(value));if(selected==value)return;selected=value;UpdateItems();SelectedIndexChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? SelectedIndexChanged;
    public RTSideBar(){FlowDirection=FlowDirection.TopDown;WrapContents=false;AutoScroll=true;Width=210;Padding=new Padding(8);SizeChanged+=(_,_)=>UpdateItems();}
    public RTButton AddItem(string caption,Action action,Image? image=null)
    {
        ArgumentNullException.ThrowIfNull(action);int index=items.Count;var button=new RTButton{Text=caption,Image=image,Width=Math.Max(44,ClientSize.Width-24),VisualStyle=RTButtonStyle.Flat,TextAlign=ContentAlignment.MiddleLeft,ImageAlign=ContentAlignment.MiddleCenter};
        button.Click+=(_,_)=>{SelectedIndex=index;action();};button.AccessibleName=caption;var tip=new ToolTip();tip.SetToolTip(button,caption);button.Disposed+=(_,_)=>tip.Dispose();items.Add((button,caption,action));Controls.Add(button);UpdateItems();return button;
    }
    private void UpdateItems()
    {
        for(int i=0;i<items.Count;i++){var item=items[i];item.Button.Width=Math.Max(40,ClientSize.Width-24);item.Button.Text=Collapsed?string.Empty:item.Caption;item.Button.VisualStyle=i==selected?RTButtonStyle.Primary:RTButtonStyle.Flat;item.Button.TextAlign=Collapsed?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft;}
    }
}
public class RTRibbonControl:RTTabControl
{
    private readonly Dictionary<Keys,Action> shortcuts=new();
    private bool collapsed;
    [DefaultValue(false)]public bool Collapsed{get=>collapsed;set{collapsed=value;Height=value?34:150;Invalidate();}}
    public RTRibbonControl(){Height=150;Dock=DockStyle.Top;}
    public void ClearPages(){shortcuts.Clear();while(TabPages.Count>0)TabPages[0].Dispose();}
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
