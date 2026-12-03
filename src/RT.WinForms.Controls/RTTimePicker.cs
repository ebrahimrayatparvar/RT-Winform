using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTTimePicker:UserControl
{
    private readonly RTNumericEdit hour=new(){Width=74,Minimum=0,Maximum=23};
    private readonly RTNumericEdit minute=new(){Width=74,Minimum=0,Maximum=59};
    private readonly RTNumericEdit second=new(){Width=74,Minimum=0,Maximum=59};
    private readonly RTLabel c1=new(){Text=":",AutoSize=true,Margin=new Padding(3,10,3,0)};
    private readonly RTLabel c2=new(){Text=":",AutoSize=true,Margin=new Padding(3,10,3,0)};
    private bool syncing;
    private TimeOnly value;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeOnly Value
    {
        get=>value;
        set
        {
            if(this.value==value)return;this.value=value;syncing=true;
            try{hour.Value=value.Hour;minute.Value=value.Minute;second.Value=value.Second;}
            finally{syncing=false;}ValueChanged?.Invoke(this,EventArgs.Empty);
        }
    }
    public event EventHandler? ValueChanged;
    public RTTimePicker()
    {
        AutoSize=true;var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false};
        flow.Controls.AddRange(new Control[]{hour,c1,minute,c2,second});Controls.Add(flow);
        hour.ValueChanged+=Changed;minute.ValueChanged+=Changed;second.ValueChanged+=Changed;Value=TimeOnly.FromDateTime(DateTime.Now);
    }
    private void Changed(object? s,EventArgs e)
    {
        if(syncing)return;value=new TimeOnly((int)hour.Value,(int)minute.Value,(int)second.Value);ValueChanged?.Invoke(this,EventArgs.Empty);
    }
}
