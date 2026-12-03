using System.ComponentModel;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTFontPicker:UserControl
{
    private readonly RTComboBox family=new(){Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTNumericEdit size=new(){Dock=DockStyle.Top,Minimum=6,Maximum=96,DecimalPlaces=1,Value=10};
    private readonly RTCheckBox bold=new(){Text="Bold",Dock=DockStyle.Top};
    private readonly RTCheckBox italic=new(){Text="Italic",Dock=DockStyle.Top};
    private readonly RTLabel preview=new(){Text="Aa Bb 123 / نمونه متن فارسی",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
    private Font? value;private bool syncing;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Font Value{get=>(Font)(value??Font).Clone();set{ArgumentNullException.ThrowIfNull(value);var copy=(Font)value.Clone();var old=this.value;this.value=copy;old?.Dispose();syncing=true;try{family.SelectedItem=copy.FontFamily.Name;size.Value=(decimal)copy.SizeInPoints;bold.Checked=copy.Bold;italic.Checked=copy.Italic;}finally{syncing=false;}ApplyPreview();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTFontPicker()
    {
        Height=260;family.Items.AddRange(FontFamily.Families.Select(x=>(object)x.Name).ToArray());Controls.Add(preview);Controls.Add(italic);Controls.Add(bold);Controls.Add(size);Controls.Add(family);
        family.SelectedIndexChanged+=Changed;size.ValueChanged+=Changed;bold.CheckedChanged+=Changed;italic.CheckedChanged+=Changed;
        if(family.Items.Count>0)family.SelectedItem=Font.FontFamily.Name;Value=Font;
    }
    private void Changed(object? s,EventArgs e){if(syncing||family.SelectedItem is not string name)return;try{var style=(bold.Checked?FontStyle.Bold:FontStyle.Regular)|(italic.Checked?FontStyle.Italic:FontStyle.Regular);Value=new Font(name,(float)size.Value,style);}catch(ArgumentException){}}
    private void ApplyPreview(){var old=preview.Font;preview.Font=(Font)(value??Font).Clone();if(!ReferenceEquals(old,Font))old.Dispose();}
    protected override void Dispose(bool disposing){if(disposing){value?.Dispose();if(preview.Font is not null&&!ReferenceEquals(preview.Font,Font))preview.Font.Dispose();}base.Dispose(disposing);}
}
