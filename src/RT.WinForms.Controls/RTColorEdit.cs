using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTColorEdit : UserControl
{
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=36,Text="…"};
    private readonly RTTextBox editor=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private Color value=Color.Black;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Value {get=>value;set{if(this.value==value)return;this.value=value;RefreshValue();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTColorEdit(){Height=32;Controls.Add(editor);Controls.Add(button);button.Click+=(_,_)=>{if(RTColorDialog.TrySelect(FindForm(),Value,out var color))Value=color;};RefreshValue();}
    private void RefreshValue(){editor.Text=$"#{value.R:X2}{value.G:X2}{value.B:X2}";}
}