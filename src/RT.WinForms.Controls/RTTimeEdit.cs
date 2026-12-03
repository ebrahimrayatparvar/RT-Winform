using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTTimeEdit:RTTextBox
{
    private TimeOnly value;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeOnly Value{get=>value;set{if(this.value==value)return;this.value=value;Text=value.ToString("HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTTimeEdit(){Text="00:00:00";}
    protected override void OnValidating(CancelEventArgs e){if(TimeOnly.TryParseExact(Text,new[]{"HH:mm","HH:mm:ss"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var time)){Value=time;Text=time.ToString("HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);}else e.Cancel=true;base.OnValidating(e);}
}