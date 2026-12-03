using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTCalculatorEdit:UserControl
{
    private readonly RTSpinEdit number=new(){Dock=DockStyle.Fill,Minimum=-1000000000m,Maximum=1000000000m,DecimalPlaces=2};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=40,Text="="};
    public RTCalculatorEdit(){Height=34;Controls.Add(number);Controls.Add(button);number.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);button.Click+=(_,_)=>Open();}
    [DefaultValue(typeof(decimal),"0")]public decimal Value{get=>number.Value;set=>number.Value=value;}
    public event EventHandler? ValueChanged;
    private void Open(){using var f=new Form{Text="Calculator",Width=320,Height=250,StartPosition=FormStartPosition.CenterParent};var left=new NumericUpDown{Dock=DockStyle.Top,Minimum=number.Minimum,Maximum=number.Maximum,DecimalPlaces=2,Value=Value};var right=new NumericUpDown{Dock=DockStyle.Top,Minimum=number.Minimum,Maximum=number.Maximum,DecimalPlaces=2};var op=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=new[]{"+","−","×","÷"}};var ok=new RTButton{Dock=DockStyle.Bottom,Text="Apply"};decimal result=Value;ok.Click+=(_,_)=>{try{result=op.SelectedIndex switch{0=>left.Value+right.Value,1=>left.Value-right.Value,2=>left.Value*right.Value,_=>left.Value/right.Value};if(result<number.Minimum||result>number.Maximum)throw new OverflowException();f.DialogResult=DialogResult.OK;}catch(ArithmeticException){MessageBox.Show(f,"Invalid calculation or result outside the supported range.");}};f.Controls.Add(right);f.Controls.Add(op);f.Controls.Add(left);f.Controls.Add(ok);if(f.ShowDialog(this)==DialogResult.OK)Value=result;}
}