using System.ComponentModel;

namespace RT.WinForms.Controls;

[DefaultEvent(nameof(ValueChanged))]
public class RTTimeSpanEdit:UserControl
{
    private readonly RTFlowLayoutPanel flow=new(){Dock=DockStyle.Fill,WrapContents=false,AutoScroll=false,Padding=new Padding(2)};
    private readonly RTButton sign=new(){Width=34,Height=30,Text="+",VisualStyle=RTButtonStyle.Outline};
    private readonly RTSpinEdit days=new(){Width=86,Minimum=0,Maximum=365000,DecimalPlaces=0};
    private readonly RTSpinEdit hours=new(){Width=58,Minimum=0,Maximum=23,DecimalPlaces=0};
    private readonly RTSpinEdit minutes=new(){Width=58,Minimum=0,Maximum=59,DecimalPlaces=0};
    private readonly RTSpinEdit seconds=new(){Width=58,Minimum=0,Maximum=59,DecimalPlaces=0};
    private readonly RTLabel dLabel=new(){Text="d",AutoSize=true,Margin=new Padding(1,8,5,0)};
    private readonly RTLabel hLabel=new(){Text="h",AutoSize=true,Margin=new Padding(1,8,5,0)};
    private readonly RTLabel mLabel=new(){Text="m",AutoSize=true,Margin=new Padding(1,8,5,0)};
    private readonly RTLabel sLabel=new(){Text="s",AutoSize=true,Margin=new Padding(1,8,2,0)};
    private TimeSpan value;
    private TimeSpan minimum=TimeSpan.FromDays(-365000),maximum=TimeSpan.FromDays(365000);
    private bool allowNegative=true,updating;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Value{get=>value;set=>SetValue(value,true);}

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Minimum
    {
        get=>minimum;
        set{if(value>maximum)throw new ArgumentOutOfRangeException(nameof(value));minimum=value;SetValue(this.value,false);}
    }

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeSpan Maximum
    {
        get=>maximum;
        set{if(value<minimum)throw new ArgumentOutOfRangeException(nameof(value));maximum=value;SetValue(this.value,false);}
    }

    [DefaultValue(true)]
    public bool AllowNegative
    {
        get=>allowNegative;
        set{if(allowNegative==value)return;allowNegative=value;sign.Visible=value;if(!value&&this.value<TimeSpan.Zero)SetValue(this.value.Duration(),true);}
    }

    public event EventHandler? ValueChanged;

    public RTTimeSpanEdit()
    {
        Height=36;Width=420;MinimumSize=new Size(250,34);
        flow.Controls.AddRange(new Control[]{sign,days,dLabel,hours,hLabel,minutes,mLabel,seconds,sLabel});Controls.Add(flow);
        sign.Click+=(_,_)=>{if(AllowNegative)SetValue(-value,true);};
        days.ValueChanged+=PartChanged;hours.ValueChanged+=PartChanged;minutes.ValueChanged+=PartChanged;seconds.ValueChanged+=PartChanged;
        SetValue(TimeSpan.Zero,false);
    }

    private void PartChanged(object? sender,EventArgs e)
    {
        if(updating)return;long totalDays=(long)days.Value;
        var composed=TimeSpan.FromDays(totalDays)+TimeSpan.FromHours((double)hours.Value)+TimeSpan.FromMinutes((double)minutes.Value)+TimeSpan.FromSeconds((double)seconds.Value);
        if(value<TimeSpan.Zero&&AllowNegative)composed=-composed;SetValue(composed,true);
    }

    private void SetValue(TimeSpan next,bool raise)
    {
        if(!AllowNegative&&next<TimeSpan.Zero)next=next.Duration();next=next<minimum?minimum:next>maximum?maximum:next;
        bool changed=next!=value;value=next;var abs=next.Duration();updating=true;
        try
        {
            sign.Text=next<TimeSpan.Zero?"−":"+";
            days.Value=Math.Clamp((decimal)abs.Days,days.Minimum,days.Maximum);
            hours.Value=abs.Hours;minutes.Value=abs.Minutes;seconds.Value=abs.Seconds;
        }
        finally{updating=false;}
        if(changed&&raise)ValueChanged?.Invoke(this,EventArgs.Empty);
    }

    public override string Text
    {
        get=>Value.ToString();
        set{if(TimeSpan.TryParse(value,System.Globalization.CultureInfo.CurrentCulture,out var parsed))Value=parsed;}
    }
}
