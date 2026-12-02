using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTFontEdit : UserControl
{
    private readonly RTTextBox editor=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=36,Text="…"};
    private Font? value;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Font Value {get=>(Font)(value??Font).Clone();set{ArgumentNullException.ThrowIfNull(value);var copy=(Font)value.Clone();var old=this.value;this.value=copy;old?.Dispose();RefreshValue();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTFontEdit(){Height=32;Controls.Add(editor);Controls.Add(button);button.Click+=(_,_)=>{using var selected=RTFontDialog.Select(FindForm(),value??Font);if(selected is not null)Value=selected;};RefreshValue();}
    private void RefreshValue(){var f=value??Font;editor.Text=$"{f.Name}, {f.SizeInPoints:0.##} pt";}
    protected override void Dispose(bool disposing){if(disposing){value?.Dispose();value=null;}base.Dispose(disposing);}
}