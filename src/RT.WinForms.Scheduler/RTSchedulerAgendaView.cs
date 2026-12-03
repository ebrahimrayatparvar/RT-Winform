using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Scheduler;

public class RTSchedulerAgendaView:UserControl
{
    private readonly RTListView list=new(){Dock=DockStyle.Fill};
    private readonly RTLabel empty=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Text="No appointments"};
    private RTSchedulerControl? scheduler;
    private DateTime from=DateTime.Today;
    private int days=30;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public DateTime From{get=>from;set{from=value.Date;RefreshAgenda();}}
    [DefaultValue(30)]public int Days{get=>days;set{days=Math.Clamp(value,1,3660);RefreshAgenda();}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTSchedulerOccurrence? SelectedOccurrence=>list.SelectedItems.Count==0?null:list.SelectedItems[0].Tag as RTSchedulerOccurrence;

    public event EventHandler<RTSchedulerAppointmentEventArgs>? AppointmentActivated;

    public RTSchedulerAgendaView()
    {
        Controls.Add(list);Controls.Add(empty);empty.BringToFront();
        list.View=View.Details;list.FullRowSelect=true;list.GridLines=false;
        list.Columns.Add("Date",120);list.Columns.Add("Time",100);list.Columns.Add("Title",240);list.Columns.Add("Location",160);list.Columns.Add("Resource",140);
        list.DoubleClick+=(_,_)=>ActivateSelected();list.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){ActivateSelected();e.Handled=true;}};
        RTCalendar.Changed+=CalendarChanged;RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }

    public void Attach(RTSchedulerControl value)
    {
        ArgumentNullException.ThrowIfNull(value);if(ReferenceEquals(scheduler,value))return;Detach();scheduler=value;
        scheduler.AppointmentChanged+=SchedulerChanged;scheduler.SelectedAppointmentChanged+=SchedulerChanged;scheduler.DisplayDateChanged+=SchedulerChanged;
        From=scheduler.DisplayDate;RefreshAgenda();
    }

    public void Detach()
    {
        if(scheduler is null)return;scheduler.AppointmentChanged-=SchedulerChanged;scheduler.SelectedAppointmentChanged-=SchedulerChanged;scheduler.DisplayDateChanged-=SchedulerChanged;scheduler=null;RefreshAgenda();
    }

    public void RefreshAgenda()
    {
        list.BeginUpdate();
        try
        {
            list.Items.Clear();
            if(scheduler is null){empty.Visible=true;return;}
            var to=from.AddDays(days);
            foreach(var occurrence in scheduler.GetOccurrences(from,to))
            {
                var item=new ListViewItem(RTCalendar.Format(occurrence.Start)){Tag=occurrence};
                item.SubItems.Add(occurrence.Start.ToString("HH:mm")+"–"+occurrence.End.ToString("HH:mm"));
                item.SubItems.Add(occurrence.Appointment.Title);
                item.SubItems.Add(occurrence.Appointment.Location??string.Empty);
                item.SubItems.Add(occurrence.Appointment.ResourceKey??string.Empty);
                list.Items.Add(item);
            }
            empty.Visible=list.Items.Count==0;if(empty.Visible)empty.BringToFront();else list.BringToFront();
            foreach(ColumnHeader column in list.Columns)column.Width=column.Index==2?Math.Max(180,list.ClientSize.Width-520):column.Width;
        }
        finally{list.EndUpdate();}
    }

    private void SchedulerChanged(object? s,EventArgs e){if(scheduler is not null)from=scheduler.DisplayDate.Date;RefreshAgenda();}
    private void CalendarChanged(object? s,EventArgs e)=>RefreshAgenda();
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;empty.BackColor=t.Surface;empty.ForeColor=RTThemeManager.Profile.Palette.MutedText;Invalidate(true);}
    private void ActivateSelected(){if(SelectedOccurrence is RTSchedulerOccurrence o)AppointmentActivated?.Invoke(this,new(o.Appointment,o.Start,o.End));}
    protected override void Dispose(bool disposing){if(disposing){Detach();RTCalendar.Changed-=CalendarChanged;RTThemeManager.Changed-=ThemeChanged;}base.Dispose(disposing);}
}
