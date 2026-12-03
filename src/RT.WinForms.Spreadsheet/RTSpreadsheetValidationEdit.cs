using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

[DefaultEvent(nameof(ValueChanged))]
public class RTSpreadsheetValidationEdit:UserControl
{
    private readonly RTComboBox kind=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=160};
    private readonly RTCheckBox allowBlank=new(){Text="Allow blank",Checked=true,AutoSize=true};
    private readonly RTCheckBox useMin=new(){Text="Minimum",AutoSize=true};
    private readonly RTCheckBox useMax=new(){Text="Maximum",AutoSize=true};
    private readonly RTSpinEdit minNumber=new(){Minimum=-1_000_000_000m,Maximum=1_000_000_000m,DecimalPlaces=4,Width=150};
    private readonly RTSpinEdit maxNumber=new(){Minimum=-1_000_000_000m,Maximum=1_000_000_000m,DecimalPlaces=4,Width=150};
    private readonly RTDatePicker minDate=new(){Width=190};
    private readonly RTDatePicker maxDate=new(){Width=190};
    private readonly RTTimeEdit minTime=new(){Width=120};
    private readonly RTTimeEdit maxTime=new(){Width=120};
    private readonly RTRoundedTextEdit listValues=new(){Width=360,PlaceholderText="Item 1, Item 2, Item 3"};
    private readonly RTRoundedTextEdit errorMessage=new(){Width=360,PlaceholderText="Validation message"};
    private readonly RTPanel minHost=new(){Height=38};
    private readonly RTPanel maxHost=new(){Height=38};
    private bool syncing;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTSpreadsheetValidation? Value{get=>Build();set=>LoadValue(value);}

    public event EventHandler? ValueChanged;

    public RTSpreadsheetValidationEdit()
    {
        AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;kind.DataSource=Enum.GetValues<RTSpreadsheetValidationKind>();
        minHost.Controls.Add(minNumber);minHost.Controls.Add(minDate);minHost.Controls.Add(minTime);
        maxHost.Controls.Add(maxNumber);maxHost.Controls.Add(maxDate);maxHost.Controls.Add(maxTime);
        var minRow=new RTFlowLayoutPanel{AutoSize=true,WrapContents=false};minRow.Controls.Add(useMin);minRow.Controls.Add(minHost);
        var maxRow=new RTFlowLayoutPanel{AutoSize=true,WrapContents=false};maxRow.Controls.Add(useMax);maxRow.Controls.Add(maxHost);
        var layout=new RTLayoutControl{Dock=DockStyle.Fill,AutoSize=true};
        layout.AddField(RTLocalization.Text("Spreadsheet.ValidationType","Validation"),kind);
        layout.AddField("",allowBlank);layout.AddField("",minRow);layout.AddField("",maxRow);
        layout.AddField(RTLocalization.Text("Spreadsheet.AllowedValues","Allowed values"),listValues);
        layout.AddField(RTLocalization.Text("Spreadsheet.ErrorMessage","Error message"),errorMessage);
        Controls.Add(layout);

        kind.SelectedIndexChanged+=Changed;allowBlank.CheckedChanged+=Changed;useMin.CheckedChanged+=Changed;useMax.CheckedChanged+=Changed;
        minNumber.ValueChanged+=Changed;maxNumber.ValueChanged+=Changed;minDate.ValueChanged+=Changed;maxDate.ValueChanged+=Changed;minTime.ValueChanged+=Changed;maxTime.ValueChanged+=Changed;
        listValues.TextChanged+=Changed;errorMessage.TextChanged+=Changed;RTSettings.Changed+=SettingsChanged;
        LoadValue(null);
    }

    private void SettingsChanged(object? s,EventArgs e){allowBlank.Text=RTLocalization.Text("Spreadsheet.AllowBlank","Allow blank");useMin.Text=RTLocalization.Text("Spreadsheet.Minimum","Minimum");useMax.Text=RTLocalization.Text("Spreadsheet.Maximum","Maximum");}

    private void Changed(object? sender,EventArgs e){if(syncing)return;UpdateEditors();ValueChanged?.Invoke(this,EventArgs.Empty);}

    private RTSpreadsheetValidation? Build()
    {
        var k=kind.SelectedItem is RTSpreadsheetValidationKind value?value:RTSpreadsheetValidationKind.Any;
        if(k==RTSpreadsheetValidationKind.Any)return null;
        decimal? min=null,max=null;DateTime? minD=null,maxD=null;IReadOnlyList<string>? allowed=null;
        if(k is RTSpreadsheetValidationKind.WholeNumber or RTSpreadsheetValidationKind.Decimal or RTSpreadsheetValidationKind.TextLength){if(useMin.Checked)min=minNumber.Value;if(useMax.Checked)max=maxNumber.Value;}
        else if(k==RTSpreadsheetValidationKind.Date){if(useMin.Checked)minD=minDate.Value?.Date;if(useMax.Checked)maxD=maxDate.Value?.Date;}
        else if(k==RTSpreadsheetValidationKind.Time){if(useMin.Checked)min=minTime.Value.Hour*60+minTime.Value.Minute+minTime.Value.Second/60m;if(useMax.Checked)max=maxTime.Value.Hour*60+maxTime.Value.Minute+maxTime.Value.Second/60m;}
        else if(k==RTSpreadsheetValidationKind.List)allowed=listValues.Text.Split(new[]{',',';','\n','\r'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Distinct(StringComparer.CurrentCultureIgnoreCase).ToArray();
        return new RTSpreadsheetValidation(k,min,max,minD,maxD,allowed,allowBlank.Checked,string.IsNullOrWhiteSpace(errorMessage.Text)?null:errorMessage.Text.Trim());
    }

    private void LoadValue(RTSpreadsheetValidation? value)
    {
        syncing=true;
        try
        {
            kind.SelectedItem=value?.Kind??RTSpreadsheetValidationKind.Any;allowBlank.Checked=value?.AllowBlank??true;
            useMin.Checked=value?.Minimum is not null||value?.MinimumDate is not null;useMax.Checked=value?.Maximum is not null||value?.MaximumDate is not null;
            minNumber.Value=Math.Clamp(value?.Minimum??0,minNumber.Minimum,minNumber.Maximum);maxNumber.Value=Math.Clamp(value?.Maximum??0,maxNumber.Minimum,maxNumber.Maximum);
            minDate.Value=value?.MinimumDate??DateTime.Today;maxDate.Value=value?.MaximumDate??DateTime.Today.AddYears(1);
            if(value?.Kind==RTSpreadsheetValidationKind.Time)
            {
                if(value.Minimum is decimal mi)minTime.Value=TimeOnly.FromTimeSpan(TimeSpan.FromMinutes((double)mi));
                if(value.Maximum is decimal ma)maxTime.Value=TimeOnly.FromTimeSpan(TimeSpan.FromMinutes((double)ma));
            }
            listValues.Text=value?.AllowedValues is null?"":string.Join(", ",value.AllowedValues);errorMessage.Text=value?.ErrorMessage??"";
            SettingsChanged(null,EventArgs.Empty);UpdateEditors();
        }
        finally{syncing=false;}
    }

    private void UpdateEditors()
    {
        var k=kind.SelectedItem is RTSpreadsheetValidationKind value?value:RTSpreadsheetValidationKind.Any;
        bool numeric=k is RTSpreadsheetValidationKind.WholeNumber or RTSpreadsheetValidationKind.Decimal or RTSpreadsheetValidationKind.TextLength;
        bool date=k==RTSpreadsheetValidationKind.Date,time=k==RTSpreadsheetValidationKind.Time,list=k==RTSpreadsheetValidationKind.List,range=numeric||date||time;
        useMin.Enabled=useMax.Enabled=range;minHost.Visible=maxHost.Visible=range;listValues.Visible=list;
        minNumber.Visible=maxNumber.Visible=numeric;minDate.Visible=maxDate.Visible=date;minTime.Visible=maxTime.Visible=time;
        minNumber.Enabled=useMin.Checked;minDate.Enabled=useMin.Checked;minTime.Enabled=useMin.Checked;
        maxNumber.Enabled=useMax.Checked;maxDate.Enabled=useMax.Checked;maxTime.Enabled=useMax.Checked;
    }

    protected override void Dispose(bool disposing){if(disposing)RTSettings.Changed-=SettingsChanged;base.Dispose(disposing);}
}

public static class RTSpreadsheetValidationDialog
{
    public static bool Show(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);
        var current=sheet.CurrentAddress is RTCellAddress a?sheet.Model.GetValidation(a):null;
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.DataValidation","Data validation"),StartPosition=FormStartPosition.CenterParent,Width=620,Height=520,MinimizeBox=false,MaximizeBox=false};
        var editor=new RTSpreadsheetValidationEdit{Dock=DockStyle.Fill,Value=current};
        var bar=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var apply=new RTButton{Text=RTLocalization.Text("Common.Apply","Apply"),DialogResult=DialogResult.OK};
        var clear=new RTButton{Text=RTLocalization.Text("Common.Reset","Reset"),VisualStyle=RTButtonStyle.Outline};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        clear.Click+=(_,_)=>editor.Value=null;bar.Controls.Add(apply);bar.Controls.Add(clear);bar.Controls.Add(cancel);form.Controls.Add(editor);form.Controls.Add(bar);form.AcceptButton=apply;form.CancelButton=cancel;
        if(form.ShowDialog(owner)!=DialogResult.OK)return false;sheet.ApplyValidationToSelection(editor.Value);return true;
    }
}
