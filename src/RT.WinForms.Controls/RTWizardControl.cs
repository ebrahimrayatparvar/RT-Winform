using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTWizardControl:UserControl
{
    private readonly RTPanel host=new(){Dock=DockStyle.Fill};
    private readonly RTFlowLayoutPanel navigation=new(){Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};
    private readonly RTButton next=new(){Text="Next"},back=new(){Text="Back",VisualStyle=RTButtonStyle.Outline};
    private readonly List<Control> pages=new();
    private int index=-1;
    public RTWizardControl(){Controls.Add(host);Controls.Add(navigation);navigation.Controls.Add(next);navigation.Controls.Add(back);back.Click+=(_,_)=>Go(index-1);next.Click+=(_,_)=>{if(index==pages.Count-1){var args=new CancelEventArgs();PageValidating?.Invoke(this,args);if(!args.Cancel)Finished?.Invoke(this,EventArgs.Empty);}else Go(index+1);};UpdateButtons();}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public int SelectedIndex=>index;
    public event EventHandler? Finished;
    public event EventHandler<CancelEventArgs>? PageValidating;
    public event EventHandler? SelectedIndexChanged;
    public void AddPage(Control page){ArgumentNullException.ThrowIfNull(page);page.Dock=DockStyle.Fill;page.Visible=false;pages.Add(page);host.Controls.Add(page);if(index<0){index=0;page.Visible=true;}UpdateButtons();}
    public bool Go(int target){if(target<0||target>=pages.Count||target==index)return false;if(target>index){var args=new CancelEventArgs();PageValidating?.Invoke(this,args);if(args.Cancel)return false;}if(index>=0)pages[index].Visible=false;index=target;pages[index].Visible=true;pages[index].BringToFront();UpdateButtons();SelectedIndexChanged?.Invoke(this,EventArgs.Empty);return true;}
    private void UpdateButtons(){back.Enabled=index>0;next.Enabled=index>=0;next.Text=index==pages.Count-1?"Finish":"Next";}
}