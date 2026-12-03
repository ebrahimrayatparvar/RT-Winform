using System.ComponentModel;
using RT.WinForms.Controls;

namespace RT.WinForms.Scheduler;

[DefaultEvent(nameof(ValueChanged))]
public class RTSchedulerAppointmentEdit:UserControl
{
    private readonly RTRoundedTextEdit title=new(){PlaceholderText="Title"};
    private readonly RTDateTimeEdit start=new(){Width=470};
    private readonly RTDateTimeEdit end=new(){Width=470};
    private readonly RTRoundedTextEdit location=new(){PlaceholderText="Location"};
    private readonly RTLookupEdit resource=new(){Width=260};
    private readonly RTColorEdit accent=new(){Width=180};
    private readonly RTRecurrenceEdit recurrence=new(){AutoSize=true};
    private Guid id=Guid.NewGuid();
    private object? tag;
    private bool syncing;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTSchedulerAppointment Value
    {
        get
        {
            if(start.Value is not DateTime s||end.Value is not DateTime e)throw new InvalidOperationException("Start and end are required.");
            if(e<=s)throw new InvalidOperationException("End must be after start.");
            return new RTSchedulerAppointment(id,title.Text.Trim(),s,e,accent.Value,string.IsNullOrWhiteSpace(location.Text)?null:location.Text.Trim(),tag,recurrence.Value,resource.Value as string);
        }
        set=>Load(value);
    }

    [Browsable(false)]public bool IsValid=>start.Value is DateTime s&&end.Value is DateTime e&&e>s&&!string.IsNullOrWhiteSpace(title.Text);
    public event EventHandler? ValueChanged;

    public RTSchedulerAppointmentEdit()
    {
        AutoScroll=true;var layout=new RTLayoutControl{Dock=DockStyle.Fill};
        layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Title","Title"),title);layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Start","Start"),start);layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.End","End"),end);layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Location","Location"),location);layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Resource","Resource"),resource);layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Accent","Accent"),accent);layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Recurrence","Recurrence"),recurrence);Controls.Add(layout);
        title.TextChanged+=Changed;start.ValueChanged+=Changed;end.ValueChanged+=Changed;location.TextChanged+=Changed;resource.ValueChanged+=Changed;accent.ValueChanged+=Changed;recurrence.ValueChanged+=Changed;
    }

    public void SetResources(IEnumerable<RTSchedulerResource> resources)
    {
        var items=resources?.Select(r=>new RTLookupItem(r.Key,r.Caption)).ToArray()??throw new ArgumentNullException(nameof(resources));
        resource.SetItems(items);
    }

    public void New(DateTime startValue,TimeSpan? duration=null)
    {
        syncing=true;
        try{id=Guid.NewGuid();tag=null;title.Text="";start.Value=startValue;end.Value=startValue+(duration??TimeSpan.FromHours(1));location.Text="";resource.Value=null;accent.Value=RT.WinForms.Core.RTThemeManager.Current.Accent;recurrence.Value=null;}
        finally{syncing=false;}ValueChanged?.Invoke(this,EventArgs.Empty);
    }

    private void Load(RTSchedulerAppointment value)
    {
        ArgumentNullException.ThrowIfNull(value);syncing=true;
        try{id=value.Id;tag=value.Tag;title.Text=value.Title;start.Value=value.Start;end.Value=value.End;location.Text=value.Location??"";resource.Value=value.ResourceKey;accent.Value=value.Accent??RT.WinForms.Core.RTThemeManager.Current.Accent;recurrence.Value=value.Recurrence;}
        finally{syncing=false;}ValueChanged?.Invoke(this,EventArgs.Empty);
    }

    private void Changed(object? sender,EventArgs e){if(!syncing)ValueChanged?.Invoke(this,EventArgs.Empty);}
}

public static class RTSchedulerAppointmentDialog
{
    public static bool TryEdit(IWin32Window owner,RTSchedulerAppointment value,IEnumerable<RTSchedulerResource> resources,out RTSchedulerAppointment result)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(value);
        using var form=new Form{Text=RT.WinForms.Core.RTLocalization.Text("Scheduler.Appointment","Appointment"),StartPosition=FormStartPosition.CenterParent,Width=680,Height=650,MinimizeBox=false,MaximizeBox=false};
        var editor=new RTSchedulerAppointmentEdit{Dock=DockStyle.Fill};editor.SetResources(resources);editor.Value=value;
        var bar=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RT.WinForms.Core.RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};var cancel=new RTButton{Text=RT.WinForms.Core.RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        bar.Controls.Add(ok);bar.Controls.Add(cancel);form.Controls.Add(editor);form.Controls.Add(bar);form.AcceptButton=ok;form.CancelButton=cancel;
        ok.Click+=(_,e)=>{if(editor.IsValid)return;form.DialogResult=DialogResult.None;RTMessageBox.Show(form,RT.WinForms.Core.RTLocalization.Text("Scheduler.Validation","Title, start and a valid end time are required."),RT.WinForms.Core.RTLocalization.Text("Scheduler.Appointment","Appointment"));};
        if(form.ShowDialog(owner)!=DialogResult.OK){result=value;return false;}
        result=editor.Value;return true;
    }
}
