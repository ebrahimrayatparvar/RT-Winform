using System.ComponentModel;
using System.Globalization;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTCurrencyEdit:UserControl
{
    private readonly RTNumericEdit numeric=new(){Dock=DockStyle.Fill,Minimum=-1000000000000m,Maximum=1000000000000m,DecimalPlaces=2};
    private readonly RTLabel symbol=new(){Dock=DockStyle.Left,Width=44,TextAlign=ContentAlignment.MiddleCenter};
    private string currencySymbol=CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
    public RTCurrencyEdit(){Height=36;Controls.Add(numeric);Controls.Add(symbol);symbol.Text=currencySymbol;numeric.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);}
    [DefaultValue(typeof(decimal),"0")]public decimal Value{get=>numeric.Value;set=>numeric.Value=value;}
    [DefaultValue(typeof(decimal),"-1000000000000")]public decimal Minimum{get=>numeric.Minimum;set=>numeric.Minimum=value;}
    [DefaultValue(typeof(decimal),"1000000000000")]public decimal Maximum{get=>numeric.Maximum;set=>numeric.Maximum=value;}
    [DefaultValue(2)]public int DecimalPlaces{get=>numeric.DecimalPlaces;set=>numeric.DecimalPlaces=value;}
    [DefaultValue(null)]public string CurrencySymbol{get=>currencySymbol;set{currencySymbol=value??CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;symbol.Text=currencySymbol;}}
    [DefaultValue(false)]public bool SymbolOnRight{get=>symbol.Dock==DockStyle.Right;set{symbol.Dock=value?DockStyle.Right:DockStyle.Left;symbol.BringToFront();}}
    public event EventHandler? ValueChanged;
}