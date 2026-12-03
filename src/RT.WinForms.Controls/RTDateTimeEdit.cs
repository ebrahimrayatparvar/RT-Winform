using System.ComponentModel;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTDateTimeEdit:UserControl
{
    private readonly RTDatePicker date=new(){Dock=DockStyle.Fill};
    private readonly RTTimePicker time=new(){Dock=DockStyle.Right,Width=245};
    private bool syncing;
    private DateTime? value=DateTime.Now;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Value
    {
        get=>value;
        set
        {
            if(this.value==value)return;this.value=value;syncing=true;
            try{date.Value=value;time.Enabled=value.HasValue;if(value.HasValue)time.Value=TimeOnly.FromDateTime(value.Value);}
            finally{syncing=false;}ValueChanged?.Invoke(this,EventArgs.Empty);
        }
    }
    [DefaultValue(true)]public bool ShowSeconds{get;set;}=true;
    public event EventHandler? ValueChanged;
    public RTDateTimeEdit(){Height=38;Controls.Add(date);Controls.Add(time);date.ValueChanged+=Changed;time.ValueChanged+=Changed;Value=DateTime.Now;}
    private void Changed(object? s,EventArgs e)
    {
        if(syncing)return;if(date.Value is not DateTime day){value=null;time.Enabled=false;ValueChanged?.Invoke(this,EventArgs.Empty);return;}
        value=day.Date+time.Value.ToTimeSpan();time.Enabled=true;ValueChanged?.Invoke(this,EventArgs.Empty);
    }
}