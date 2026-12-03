using System.ComponentModel;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTNullableDatePicker:UserControl
{
    private readonly RTDatePicker picker=new(){Dock=DockStyle.Fill};
    private readonly RTButton clear=new(){Dock=DockStyle.Right,Width=36,Text="×",VisualStyle=RTButtonStyle.Flat};
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Value{get=>picker.Value;set=>picker.Value=value;}
    [DefaultValue(true)]public bool ShowClearButton{get=>clear.Visible;set=>clear.Visible=value;}
    public event EventHandler? ValueChanged;
    public RTNullableDatePicker(){Height=36;Controls.Add(picker);Controls.Add(clear);picker.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);clear.Click+=(_,_)=>Value=null;}
}