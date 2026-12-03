using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Scheduler;

public class RTSchedulerNavigator:UserControl
{
    private readonly RTButton previous=new(){Text="‹",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton today=new(){Text="Today",Width=90,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton next=new(){Text="›",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTComboBox view=new(){Width=110,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTLabel date=new(){AutoSize=false,Width=180,TextAlign=ContentAlignment.MiddleCenter};
    private RTSchedulerControl? scheduler;

    public RTSchedulerNavigator()
    {
        Height=44;var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(4)};
        view.DataSource=Enum.GetValues<RTSchedulerView>();flow.Controls.AddRange(new Control[]{previous,today,next,date,view});Controls.Add(flow);
        previous.Click+=(_,_)=>scheduler?.Previous();next.Click+=(_,_)=>scheduler?.Next();today.Click+=(_,_)=>scheduler?.Today();
        view.SelectedIndexChanged+=(_,_)=>{if(scheduler is not null&&view.SelectedItem is RTSchedulerView v)scheduler.View=v;};
        RTCalendar.Changed+=CalendarChanged;UpdateDate();
    }

    public void Attach(RTSchedulerControl value)
    {
        ArgumentNullException.ThrowIfNull(value);if(ReferenceEquals(scheduler,value))return;Detach();scheduler=value;
        scheduler.DisplayDateChanged+=SchedulerChanged;scheduler.ViewChanged+=SchedulerViewChanged;view.SelectedItem=scheduler.View;UpdateDate();
    }

    public void Detach()
    {
        if(scheduler is null)return;scheduler.DisplayDateChanged-=SchedulerChanged;scheduler.ViewChanged-=SchedulerViewChanged;scheduler=null;
    }

    private void SchedulerChanged(object? s,EventArgs e)=>UpdateDate();
    private void SchedulerViewChanged(object? s,EventArgs e){if(scheduler is not null)view.SelectedItem=scheduler.View;UpdateDate();}
    private void CalendarChanged(object? s,EventArgs e)=>UpdateDate();
    private void UpdateDate(){date.Text=scheduler is null?string.Empty:RTCalendar.Format(scheduler.DisplayDate);today.Text=RTLocalization.Text("Calendar.Today","Today");}
    protected override void Dispose(bool disposing){if(disposing){Detach();RTCalendar.Changed-=CalendarChanged;}base.Dispose(disposing);}
}
