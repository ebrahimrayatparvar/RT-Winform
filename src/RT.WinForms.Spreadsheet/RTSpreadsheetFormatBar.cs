using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public class RTSpreadsheetFormatBar:UserControl
{
    private readonly RTButton bold=new(){Text="B",Width=38,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton italic=new(){Text="I",Width=38,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton underline=new(){Text="U",Width=38,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton fore=new(){Text="A",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton back=new(){Text="▣",Width=42,VisualStyle=RTButtonStyle.Outline};
    private readonly RTComboBox align=new(){Width=110,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTComboBox format=new(){Width=120,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTCheckBox wrap=new(){Text="Wrap",AutoSize=true};
    private readonly RTButton clear=new(){Text="Clear format",Width=100,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton validation=new(){Text="Validation",Width=100,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton conditional=new(){Text="Conditional",Width=110,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton lockCells=new(){Width=90,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton unlockCells=new(){Width=95,VisualStyle=RTButtonStyle.Outline};
    private RTSpreadsheetControl? sheet;

    public RTSpreadsheetFormatBar()
    {
        Height=44;var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(4)};
        align.DataSource=new[]{"General","Left","Center","Right"};
        format.DataSource=new[]{"General","N0","N2","N4","C2","P0","P2"};
        flow.Controls.AddRange(new Control[]{bold,italic,underline,fore,back,align,format,wrap,validation,conditional,lockCells,unlockCells,clear});Controls.Add(flow);
        bold.Click+=(_,_)=>Toggle(s=>s with{Bold=!s.Bold});italic.Click+=(_,_)=>Toggle(s=>s with{Italic=!s.Italic});underline.Click+=(_,_)=>Toggle(s=>s with{Underline=!s.Underline});
        fore.Click+=(_,_)=>ChooseColor(true);back.Click+=(_,_)=>ChooseColor(false);
        align.SelectedIndexChanged+=(_,_)=>{if(sheet is null)return;var value=align.SelectedIndex switch{1=>DataGridViewContentAlignment.MiddleLeft,2=>DataGridViewContentAlignment.MiddleCenter,3=>DataGridViewContentAlignment.MiddleRight,_=>DataGridViewContentAlignment.NotSet};sheet.UpdateSelectionStyle(s=>s with{Alignment=value});};
        format.SelectedIndexChanged+=(_,_)=>{if(sheet is null)return;string? value=format.SelectedItem as string;sheet.UpdateSelectionStyle(s=>s with{NumberFormat=value=="General"?null:value});};
        wrap.CheckedChanged+=(_,_)=>{if(sheet is not null)sheet.UpdateSelectionStyle(s=>s with{Wrap=wrap.Checked});};
        clear.Click+=(_,_)=>sheet?.ClearStyleFromSelection();validation.Click+=(_,_)=>{if(sheet is not null)RTSpreadsheetValidationDialog.Show(this,sheet);};conditional.Click+=(_,_)=>{if(sheet is not null)RTSpreadsheetConditionalFormatDialog.Show(this,sheet);};
        lockCells.Click+=(_,_)=>sheet?.UpdateSelectionStyle(s=>s with{Locked=true});
        unlockCells.Click+=(_,_)=>sheet?.UpdateSelectionStyle(s=>s with{Locked=false});
        RTSettings.Changed+=SettingsChanged;UpdateText();
    }

    public void Attach(RTSpreadsheetControl value)
    {
        if(ReferenceEquals(sheet,value))return;Detach();sheet=value??throw new ArgumentNullException(nameof(value));sheet.ProtectionChanged+=ProtectionChanged;UpdateState();
    }
    public void Detach(){if(sheet is not null)sheet.ProtectionChanged-=ProtectionChanged;sheet=null;UpdateState();}
    private void ProtectionChanged(object? sender,EventArgs e)=>UpdateState();
    private void UpdateState()
    {
        bool enabled=sheet is not null&&(!sheet.IsProtected||sheet.Protection.AllowFormatCells);
        foreach(Control control in Controls.Cast<Control>().SelectMany(Flatten))control.Enabled=enabled;
    }
    private static IEnumerable<Control> Flatten(Control root){foreach(Control child in root.Controls){yield return child;foreach(var nested in Flatten(child))yield return nested;}}

    private void Toggle(Func<RTSpreadsheetCellStyle,RTSpreadsheetCellStyle> update)=>sheet?.UpdateSelectionStyle(update);
    private void ChooseColor(bool foreground)
    {
        if(sheet is null)return;Color initial=foreground?RTThemeManager.Current.Text:RTThemeManager.Current.Surface;
        if(!RTColorDialog.TrySelect(this,initial,out var color))return;
        if(foreground)sheet.UpdateSelectionStyle(s=>s with{ForeColorArgb=color.ToArgb()});
        else sheet.UpdateSelectionStyle(s=>s with{BackColorArgb=color.ToArgb()});
    }
    private void SettingsChanged(object? s,EventArgs e)=>UpdateText();
    private void UpdateText(){wrap.Text=RTLocalization.Text("Spreadsheet.Wrap","Wrap");clear.Text=RTLocalization.Text("Spreadsheet.ClearFormat","Clear format");validation.Text=RTLocalization.Text("Spreadsheet.DataValidation","Data validation");conditional.Text=RTLocalization.Text("Spreadsheet.ConditionalFormatting","Conditional formatting");lockCells.Text=RTLocalization.Text("Spreadsheet.LockCells","Lock cells");unlockCells.Text=RTLocalization.Text("Spreadsheet.UnlockCells","Unlock cells");}
    protected override void Dispose(bool disposing){if(disposing){Detach();RTSettings.Changed-=SettingsChanged;}base.Dispose(disposing);}
}
