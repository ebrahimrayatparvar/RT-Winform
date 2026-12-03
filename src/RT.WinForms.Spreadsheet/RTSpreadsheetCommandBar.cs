using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public class RTSpreadsheetCommandBar:UserControl
{
    private readonly RTButton undo=new(){Width=70,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton redo=new(){Width=70,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton insertRow=new(){Width=95,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton deleteRow=new(){Width=95,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton insertColumn=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton deleteColumn=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton freeze=new(){Width=90,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton unfreeze=new(){Width=90,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton names=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton merge=new(){Width=85,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton unmerge=new(){Width=85,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton protect=new(){Width=95,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton unprotect=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTLabel address=new(){Width=80,AutoSize=false,TextAlign=ContentAlignment.MiddleCenter,Tone=RTLabelTone.Muted};
    private RTSpreadsheetControl? sheet;

    public RTSpreadsheetCommandBar()
    {
        Height=44;var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(4)};
        flow.Controls.AddRange(new Control[]{undo,redo,insertRow,deleteRow,insertColumn,deleteColumn,freeze,unfreeze,merge,unmerge,names,protect,unprotect,address});Controls.Add(flow);
        undo.Click+=(_,_)=>sheet?.Model.Undo();redo.Click+=(_,_)=>sheet?.Model.Redo();
        insertRow.Click+=(_,_)=>{if(sheet?.CurrentAddress is RTCellAddress a)sheet.InsertRows(a.Row);};
        deleteRow.Click+=(_,_)=>{if(sheet?.CurrentAddress is RTCellAddress a&&sheet.SheetRows>1)sheet.DeleteRows(a.Row);};
        insertColumn.Click+=(_,_)=>{if(sheet?.CurrentAddress is RTCellAddress a)sheet.InsertColumns(a.Column);};
        deleteColumn.Click+=(_,_)=>{if(sheet?.CurrentAddress is RTCellAddress a&&sheet.SheetColumns>1)sheet.DeleteColumns(a.Column);};
        freeze.Click+=(_,_)=>{if(sheet?.CurrentAddress is RTCellAddress a)sheet.FreezePanes(a.Row,a.Column);};
        unfreeze.Click+=(_,_)=>sheet?.UnfreezePanes();names.Click+=(_,_)=>{if(sheet is not null)RTSpreadsheetNameManager.Show(this,sheet);};
        merge.Click+=(_,_)=>sheet?.MergeSelection();
        unmerge.Click+=(_,_)=>{if(sheet?.CurrentAddress is RTCellAddress current)sheet.UnmergeAt(current);};
        protect.Click+=(_,_)=>{if(sheet is not null)RTSpreadsheetProtectionDialog.Protect(this,sheet);};
        unprotect.Click+=(_,_)=>{if(sheet is not null)RTSpreadsheetProtectionDialog.Unprotect(this,sheet);};
        RTSettings.Changed+=SettingsChanged;UpdateText();UpdateState();
    }

    public void Attach(RTSpreadsheetControl value)
    {
        if(ReferenceEquals(sheet,value))return;Detach();sheet=value??throw new ArgumentNullException(nameof(value));sheet.SelectionChanged+=SheetChanged;sheet.Model.HistoryChanged+=SheetChanged;sheet.ProtectionChanged+=SheetChanged;UpdateState();
    }
    public void Detach(){if(sheet is not null){sheet.SelectionChanged-=SheetChanged;sheet.Model.HistoryChanged-=SheetChanged;sheet.ProtectionChanged-=SheetChanged;}sheet=null;UpdateState();}
    private void SheetChanged(object? s,EventArgs e)=>UpdateState();
    private void SettingsChanged(object? s,EventArgs e)=>UpdateText();

    private void UpdateText()
    {
        undo.Text=RTLocalization.Text("Spreadsheet.Undo","Undo");redo.Text=RTLocalization.Text("Spreadsheet.Redo","Redo");
        insertRow.Text=RTLocalization.Text("Spreadsheet.InsertRow","Insert row");deleteRow.Text=RTLocalization.Text("Spreadsheet.DeleteRow","Delete row");
        insertColumn.Text=RTLocalization.Text("Spreadsheet.InsertColumn","Insert column");deleteColumn.Text=RTLocalization.Text("Spreadsheet.DeleteColumn","Delete column");
        freeze.Text=RTLocalization.Text("Spreadsheet.Freeze","Freeze");unfreeze.Text=RTLocalization.Text("Spreadsheet.Unfreeze","Unfreeze");names.Text=RTLocalization.Text("Spreadsheet.NameManager","Name manager");merge.Text=RTLocalization.Text("Spreadsheet.Merge","Merge");unmerge.Text=RTLocalization.Text("Spreadsheet.Unmerge","Unmerge");protect.Text=RTLocalization.Text("Spreadsheet.ProtectSheet","Protect");unprotect.Text=RTLocalization.Text("Spreadsheet.UnprotectSheet","Unprotect");
    }
    private void UpdateState()
    {
        bool attached=sheet is not null;undo.Enabled=attached&&sheet!.Model.CanUndo;redo.Enabled=attached&&sheet!.Model.CanRedo;
        bool structure=attached&&(!sheet!.IsProtected||sheet.Protection.AllowStructure);bool format=attached&&(!sheet!.IsProtected||sheet.Protection.AllowFormatCells);
        insertRow.Enabled=deleteRow.Enabled=insertColumn.Enabled=deleteColumn.Enabled=structure;freeze.Enabled=unfreeze.Enabled=names.Enabled=attached;merge.Enabled=unmerge.Enabled=format;
        protect.Enabled=attached&&!sheet!.IsProtected;unprotect.Enabled=attached&&sheet!.IsProtected;
        address.Text=sheet?.CurrentAddress?.ToString()??"";
    }
    protected override void Dispose(bool disposing){if(disposing){Detach();RTSettings.Changed-=SettingsChanged;}base.Dispose(disposing);}
}
