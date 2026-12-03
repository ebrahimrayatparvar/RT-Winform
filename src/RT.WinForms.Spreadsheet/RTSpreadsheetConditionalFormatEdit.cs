using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

[DefaultEvent(nameof(ValueChanged))]
public class RTSpreadsheetConditionalFormatEdit:UserControl
{
    private readonly RTRoundedTextEdit range=new(){Width=180,PlaceholderText="A1:D20"};
    private readonly RTComboBox op=new(){Width=170,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTRoundedTextEdit value1=new(){Width=180};
    private readonly RTRoundedTextEdit value2=new(){Width=180};
    private readonly RTColorEdit fore=new(){Width=180};
    private readonly RTColorEdit back=new(){Width=180};
    private readonly RTCheckBox bold=new(){Text="Bold",AutoSize=true};
    private readonly RTCheckBox italic=new(){Text="Italic",AutoSize=true};
    private readonly RTCheckBox stop=new(){Text="Stop if true",Checked=true,AutoSize=true};
    private bool syncing;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTSpreadsheetConditionalRule? Value{get=>Build();set=>LoadValue(value);}
    public event EventHandler? ValueChanged;

    public RTSpreadsheetConditionalFormatEdit()
    {
        AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;op.DataSource=Enum.GetValues<RTConditionalOperator>();
        var styles=new RTFlowLayoutPanel{AutoSize=true,WrapContents=false};styles.Controls.Add(bold);styles.Controls.Add(italic);styles.Controls.Add(stop);
        var layout=new RTLayoutControl{Dock=DockStyle.Fill,AutoSize=true};
        layout.AddField(RTLocalization.Text("Spreadsheet.Range","Range"),range);
        layout.AddField(RTLocalization.Text("Spreadsheet.Operator","Operator"),op);
        layout.AddField(RTLocalization.Text("Spreadsheet.Value","Value"),value1);
        layout.AddField(RTLocalization.Text("Spreadsheet.SecondValue","Second value"),value2);
        layout.AddField(RTLocalization.Text("Spreadsheet.ForeColor","Text color"),fore);
        layout.AddField(RTLocalization.Text("Spreadsheet.BackColor","Background"),back);
        layout.AddField("",styles);Controls.Add(layout);
        range.TextChanged+=Changed;op.SelectedIndexChanged+=Changed;value1.TextChanged+=Changed;value2.TextChanged+=Changed;fore.ValueChanged+=Changed;back.ValueChanged+=Changed;bold.CheckedChanged+=Changed;italic.CheckedChanged+=Changed;stop.CheckedChanged+=Changed;
        RTSettings.Changed+=SettingsChanged;LoadValue(null);
    }

    private void SettingsChanged(object? s,EventArgs e){bold.Text=RTLocalization.Text("Spreadsheet.Bold","Bold");italic.Text=RTLocalization.Text("Spreadsheet.Italic","Italic");stop.Text=RTLocalization.Text("Spreadsheet.StopIfTrue","Stop if true");}
    private void Changed(object? s,EventArgs e){if(syncing)return;UpdateEditors();ValueChanged?.Invoke(this,EventArgs.Empty);}
    private void UpdateEditors(){var value=op.SelectedItem is RTConditionalOperator o?o:RTConditionalOperator.Equals;bool none=value is RTConditionalOperator.IsBlank or RTConditionalOperator.IsNotBlank;value1.Enabled=!none;value2.Enabled=value==RTConditionalOperator.Between;}

    private RTSpreadsheetConditionalRule? Build()
    {
        if(!RTCellRange.TryParse(range.Text,out _))return null;var operation=op.SelectedItem is RTConditionalOperator o?o:RTConditionalOperator.Equals;
        var style=new RTSpreadsheetCellStyle(ForeColorArgb:fore.Value.ToArgb(),BackColorArgb:back.Value.ToArgb(),Bold:bold.Checked,Italic:italic.Checked);
        return new RTSpreadsheetConditionalRule(range.Text.Trim().ToUpperInvariant(),operation,string.IsNullOrWhiteSpace(value1.Text)?null:value1.Text.Trim(),string.IsNullOrWhiteSpace(value2.Text)?null:value2.Text.Trim(),style,stop.Checked);
    }

    private void LoadValue(RTSpreadsheetConditionalRule? value)
    {
        syncing=true;
        try
        {
            range.Text=value?.Range??"A1:A10";op.SelectedItem=value?.Operator??RTConditionalOperator.Greater;value1.Text=value?.Value??"";value2.Text=value?.SecondValue??"";
            fore.Value=value?.Style.ForeColorArgb is int f?Color.FromArgb(f):RTThemeManager.Current.Text;
            back.Value=value?.Style.BackColorArgb is int b?Color.FromArgb(b):RTThemeManager.Profile.Palette.SurfaceAlt;
            bold.Checked=value?.Style.Bold??false;italic.Checked=value?.Style.Italic??false;stop.Checked=value?.StopIfTrue??true;SettingsChanged(null,EventArgs.Empty);UpdateEditors();
        }
        finally{syncing=false;}
    }

    protected override void Dispose(bool disposing){if(disposing)RTSettings.Changed-=SettingsChanged;base.Dispose(disposing);}
}

public static class RTSpreadsheetConditionalFormatDialog
{
    public static bool Show(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.ConditionalFormatting","Conditional formatting"),StartPosition=FormStartPosition.CenterParent,Width=620,Height=510,MinimizeBox=false,MaximizeBox=false};
        var editor=new RTSpreadsheetConditionalFormatEdit{Dock=DockStyle.Fill};
        if(sheet.CurrentAddress is RTCellAddress current)editor.Value=new RTSpreadsheetConditionalRule(current+":"+current,RTConditionalOperator.Greater,"0",null,new RTSpreadsheetCellStyle(BackColorArgb:Color.LightYellow.ToArgb()));
        var bar=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var add=new RTButton{Text=RTLocalization.Text("Common.Apply","Apply"),DialogResult=DialogResult.OK};var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        bar.Controls.Add(add);bar.Controls.Add(cancel);form.Controls.Add(editor);form.Controls.Add(bar);form.AcceptButton=add;form.CancelButton=cancel;
        add.Click+=(_,_)=>{if(editor.Value is not null)return;form.DialogResult=DialogResult.None;RTMessageBox.Show(form,RTLocalization.Text("Spreadsheet.InvalidRule","Enter a valid range and rule."),form.Text);};
        if(form.ShowDialog(owner)!=DialogResult.OK||editor.Value is not RTSpreadsheetConditionalRule rule)return false;sheet.AddConditionalRule(rule);return true;
    }
}
