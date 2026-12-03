using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTDateEdit:RTRoundedTextEdit
{
    private DateTime? value;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Value{get=>value;set{if(this.value==value)return;this.value=value;RefreshDisplay();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTDateEdit(){RTCalendar.Changed+=CalendarChanged;Validating+=ValidateText;}
    private void CalendarChanged(object? s,EventArgs e)=>RefreshDisplay();
    private void RefreshDisplay(){Text=value.HasValue?RTCalendar.Format(value.Value):string.Empty;Invalid=false;}
    private void ValidateText(object? sender,CancelEventArgs e)
    {
        if(string.IsNullOrWhiteSpace(Text)){Value=null;Invalid=false;return;}
        if(RTCalendar.TryParse(Text,out var parsed)){if(value?.Date!=parsed.Date)Value=value.HasValue?value.Value.Date.Add(parsed.Date-DateTime.MinValue.Date):parsed;else RefreshDisplay();Invalid=false;}
        else{Invalid=true;e.Cancel=true;}
    }
    protected override void Dispose(bool disposing){if(disposing)RTCalendar.Changed-=CalendarChanged;base.Dispose(disposing);}
}