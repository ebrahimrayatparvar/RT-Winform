using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTColorPicker:UserControl
{
    private readonly TrackBar red=new(){Minimum=0,Maximum=255,TickFrequency=32,Dock=DockStyle.Top};
    private readonly TrackBar green=new(){Minimum=0,Maximum=255,TickFrequency=32,Dock=DockStyle.Top};
    private readonly TrackBar blue=new(){Minimum=0,Maximum=255,TickFrequency=32,Dock=DockStyle.Top};
    private readonly TrackBar alpha=new(){Minimum=0,Maximum=255,TickFrequency=32,Dock=DockStyle.Top,Value=255};
    private readonly RTPanel preview=new(){Dock=DockStyle.Top,Height=48};
    private Color value=Color.Black;private bool syncing;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Value{get=>value;set{if(this.value==value)return;this.value=value;syncing=true;try{red.Value=value.R;green.Value=value.G;blue.Value=value.B;alpha.Value=value.A;}finally{syncing=false;}preview.BackColor=value;ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(true)]public bool ShowAlpha{get=>alpha.Visible;set=>alpha.Visible=value;}
    public event EventHandler? ValueChanged;
    public RTColorPicker(){Height=220;Controls.Add(alpha);Controls.Add(blue);Controls.Add(green);Controls.Add(red);Controls.Add(preview);red.ValueChanged+=Changed;green.ValueChanged+=Changed;blue.ValueChanged+=Changed;alpha.ValueChanged+=Changed;Value=Color.Black;}
    private void Changed(object? s,EventArgs e){if(syncing)return;value=Color.FromArgb(alpha.Value,red.Value,green.Value,blue.Value);preview.BackColor=value;ValueChanged?.Invoke(this,EventArgs.Empty);}
}
