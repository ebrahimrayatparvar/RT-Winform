using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;
using System.Globalization;

namespace RT.WinForms.Scheduler;

[DefaultEvent(nameof(ValueChanged))]
public class RTRecurrenceEdit:UserControl
{
    private readonly RTComboBox frequency=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
    private readonly RTSpinEdit interval=new(){Minimum=1,Maximum=365,Value=1,Width=80};
    private readonly RTCheckBox limitCount=new(){AutoSize=true};
    private readonly RTSpinEdit count=new(){Minimum=1,Maximum=10000,Value=10,Width=80};
    private readonly RTCheckBox limitUntil=new(){AutoSize=true};
    private readonly RTDatePicker until=new(){Width=190};
    private readonly RTFlowLayoutPanel weekDays=new(){AutoSize=true,WrapContents=true};
    private readonly Dictionary<DayOfWeek,RTCheckBox> dayChecks=new();
    private bool syncing;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTRecurrenceRule? Value
    {
        get=>BuildValue();
        set=>LoadValue(value);
    }

    public event EventHandler? ValueChanged;

    public RTRecurrenceEdit()
    {
        AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;
        frequency.DataSource=Enum.GetValues<RTRecurrenceFrequency>();
        var layout=new RTLayoutControl{AutoSize=true,Dock=DockStyle.Fill};
        layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Frequency","Frequency"),frequency);
        layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Interval","Interval"),interval);

        var countRow=new RTFlowLayoutPanel{AutoSize=true,WrapContents=false};countRow.Controls.Add(limitCount);countRow.Controls.Add(count);
        layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.Occurrences","Occurrences"),countRow);
        var untilRow=new RTFlowLayoutPanel{AutoSize=true,WrapContents=false};untilRow.Controls.Add(limitUntil);untilRow.Controls.Add(until);
        layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.EndDate","End date"),untilRow);

        foreach(var day in new[]{DayOfWeek.Saturday,DayOfWeek.Sunday,DayOfWeek.Monday,DayOfWeek.Tuesday,DayOfWeek.Wednesday,DayOfWeek.Thursday,DayOfWeek.Friday})
        {
            var check=new RTCheckBox{Text=ShortDay(day),AutoSize=true,Tag=day};check.CheckedChanged+=Changed;dayChecks.Add(day,check);weekDays.Controls.Add(check);
        }
        layout.AddField(RT.WinForms.Core.RTLocalization.Text("Scheduler.WeekDays","Week days"),weekDays);
        limitCount.Text=RT.WinForms.Core.RTLocalization.Text("Scheduler.Count","Count");limitUntil.Text=RT.WinForms.Core.RTLocalization.Text("Scheduler.Until","Until");
        Controls.Add(layout);
        RTSettings.Changed+=SettingsChanged;

        frequency.SelectedIndexChanged+=Changed;interval.ValueChanged+=Changed;limitCount.CheckedChanged+=Changed;count.ValueChanged+=Changed;limitUntil.CheckedChanged+=Changed;until.ValueChanged+=Changed;
        LoadValue(null);
    }

    private static string ShortDay(DayOfWeek day)=>CultureInfo.CurrentUICulture.DateTimeFormat.GetAbbreviatedDayName(day);
    private void SettingsChanged(object? sender,EventArgs e)
    {
        foreach(var pair in dayChecks)pair.Value.Text=ShortDay(pair.Key);
    }

    protected override void Dispose(bool disposing){if(disposing)RTSettings.Changed-=SettingsChanged;base.Dispose(disposing);}

    private void Changed(object? sender,EventArgs e)
    {
        if(syncing)return;UpdateEnabled();ValueChanged?.Invoke(this,EventArgs.Empty);
    }

    private void UpdateEnabled()
    {
        var f=frequency.SelectedItem is RTRecurrenceFrequency value?value:RTRecurrenceFrequency.None;
        interval.Enabled=f!=RTRecurrenceFrequency.None;
        count.Enabled=limitCount.Checked&&f!=RTRecurrenceFrequency.None;
        until.Enabled=limitUntil.Checked&&f!=RTRecurrenceFrequency.None;
        weekDays.Enabled=f==RTRecurrenceFrequency.Weekly;
    }

    private RTRecurrenceRule? BuildValue()
    {
        var f=frequency.SelectedItem is RTRecurrenceFrequency value?value:RTRecurrenceFrequency.None;
        if(f==RTRecurrenceFrequency.None)return null;
        IReadOnlyList<DayOfWeek>? days=f==RTRecurrenceFrequency.Weekly?dayChecks.Where(x=>x.Value.Checked).Select(x=>x.Key).ToArray():null;
        return new RTRecurrenceRule(
            f,
            (int)interval.Value,
            limitCount.Checked?(int)count.Value:null,
            limitUntil.Checked?until.Value?.Date:null,
            days is {Count:>0}?days:null);
    }

    private void LoadValue(RTRecurrenceRule? value)
    {
        syncing=true;
        try
        {
            frequency.SelectedItem=value?.Frequency??RTRecurrenceFrequency.None;
            interval.Value=Math.Clamp(value?.SafeInterval??1,(int)interval.Minimum,(int)interval.Maximum);
            limitCount.Checked=value?.Count is not null;
            count.Value=Math.Clamp(value?.Count??10,(int)count.Minimum,(int)count.Maximum);
            limitUntil.Checked=value?.Until is not null;
            until.Value=value?.Until?.Date??DateTime.Today.AddMonths(1);
            foreach(var pair in dayChecks)pair.Value.Checked=value?.DaysOfWeek?.Contains(pair.Key)==true;
            UpdateEnabled();
        }
        finally{syncing=false;}
    }
}
