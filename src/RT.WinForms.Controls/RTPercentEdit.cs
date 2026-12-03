using System.ComponentModel;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTPercentEdit:UserControl
{
    private readonly RTNumericEdit numeric=new(){Dock=DockStyle.Fill,Minimum=-100000m,Maximum=100000m,DecimalPlaces=2};
    private readonly RTLabel suffix=new(){Dock=DockStyle.Right,Width=32,Text="%",TextAlign=ContentAlignment.MiddleCenter};
    [DefaultValue(typeof(decimal),"0")]public decimal Value{get=>numeric.Value;set=>numeric.Value=value;}
    [DefaultValue(typeof(decimal),"-100000")]public decimal Minimum{get=>numeric.Minimum;set=>numeric.Minimum=value;}
    [DefaultValue(typeof(decimal),"100000")]public decimal Maximum{get=>numeric.Maximum;set=>numeric.Maximum=value;}
    [DefaultValue(2)]public int DecimalPlaces{get=>numeric.DecimalPlaces;set=>numeric.DecimalPlaces=value;}
    [DefaultValue(false)]public bool ValueIsFraction{get;set;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public decimal FractionValue{get=>ValueIsFraction?Value:Value/100m;set=>Value=ValueIsFraction?value:value*100m;}
    public event EventHandler? ValueChanged;
    public RTPercentEdit(){Height=36;Controls.Add(numeric);Controls.Add(suffix);numeric.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);}
}