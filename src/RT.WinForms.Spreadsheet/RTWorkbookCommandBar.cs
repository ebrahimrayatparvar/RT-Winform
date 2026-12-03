using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public class RTWorkbookCommandBar:UserControl
{
    private readonly RTButton add=new(){Width=92,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton rename=new(){Width=100,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton remove=new(){Width=100,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton save=new(){Width=90,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton open=new(){Width=90,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton importCsv=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton exportCsv=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton importXlsx=new(){Width=110,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton exportXlsx=new(){Width=110,VisualStyle=RTButtonStyle.Outline};
    private readonly RTLabel active=new(){Width=150,AutoSize=false,TextAlign=ContentAlignment.MiddleLeft,Tone=RTLabelTone.Muted};
    private RTWorkbookControl? workbook;

    public RTWorkbookCommandBar()
    {
        Height=44;var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Padding=new Padding(4)};
        flow.Controls.AddRange(new Control[]{add,rename,remove,save,open,importXlsx,exportXlsx,importCsv,exportCsv,active});Controls.Add(flow);
        add.Click+=(_,_)=>AddSheet();rename.Click+=(_,_)=>Rename();remove.Click+=(_,_)=>Remove();save.Click+=(_,_)=>Save();open.Click+=(_,_)=>Open();importCsv.Click+=(_,_)=>ImportCsv();exportCsv.Click+=(_,_)=>ExportCsv();importXlsx.Click+=(_,_)=>ImportXlsx();exportXlsx.Click+=(_,_)=>ExportXlsx();
        RTSettings.Changed+=SettingsChanged;UpdateText();UpdateState();
    }

    public void Attach(RTWorkbookControl value)
    {
        if(ReferenceEquals(workbook,value))return;Detach();workbook=value??throw new ArgumentNullException(nameof(value));workbook.ActiveSheetChanged+=WorkbookChanged;workbook.WorkbookChanged+=WorkbookChanged;UpdateState();
    }
    public void Detach(){if(workbook is not null){workbook.ActiveSheetChanged-=WorkbookChanged;workbook.WorkbookChanged-=WorkbookChanged;}workbook=null;UpdateState();}
    private void WorkbookChanged(object? s,EventArgs e)=>UpdateState();

    private void AddSheet()
    {
        if(workbook is null)return;string? name=RTInputDialog.Show(this,RTLocalization.Text("Spreadsheet.AddSheet","Add sheet"),RTLocalization.Text("Spreadsheet.SheetName","Sheet name"),"Sheet"+(workbook.Sheets.Count+1));
        if(!string.IsNullOrWhiteSpace(name))workbook.AddSheet(name);
    }
    private void Rename()
    {
        if(workbook?.ActiveSheet is not RTWorkbookSheet sheet)return;string? name=RTInputDialog.Show(this,RTLocalization.Text("Spreadsheet.RenameSheet","Rename sheet"),RTLocalization.Text("Spreadsheet.SheetName","Sheet name"),sheet.Name);
        if(!string.IsNullOrWhiteSpace(name)&&!workbook.RenameSheet(sheet.Name,name))RTMessageBox.Show(this,RTLocalization.Text("Spreadsheet.DuplicateSheet","A sheet with this name already exists."),RTLocalization.Text("Spreadsheet.Workbook","Workbook"));
    }
    private void Remove()
    {
        if(workbook?.ActiveSheet is not RTWorkbookSheet sheet)return;
        if(RTMessageBox.Show(this,RTLocalization.Text("Spreadsheet.ConfirmDeleteSheet","Delete the selected sheet?"),RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)workbook.RemoveSheet(sheet.Name);
    }
    private void Save()
    {
        if(workbook is null)return;string? path=RTSaveFileDialog.Select(this,"RT Workbook JSON|*.rtwb.json|JSON|*.json","workbook.rtwb.json");if(path is null)return;
        try{workbook.SaveJson(path);}catch(Exception ex){RTMessageBox.Show(this,ex.Message,RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private void Open()
    {
        if(workbook is null)return;string? path=RTOpenFileDialog.Select(this,"RT Workbook JSON|*.rtwb.json;*.json").FirstOrDefault();if(path is null)return;
        try{workbook.LoadJson(path);}catch(Exception ex){RTMessageBox.Show(this,ex.Message,RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private void ImportXlsx()
    {
        if(workbook is null)return;string? path=RTOpenFileDialog.Select(this,"Excel workbook|*.xlsx").FirstOrDefault();if(path is null)return;
        try{RTXlsxWorkbookSerializer.Read(path,workbook);}catch(Exception ex){RTMessageBox.Show(this,ex.Message,RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private void ExportXlsx()
    {
        if(workbook is null)return;string? path=RTSaveFileDialog.Select(this,"Excel workbook|*.xlsx","workbook.xlsx");if(path is null)return;
        try{RTXlsxWorkbookSerializer.Write(path,workbook);}catch(Exception ex){RTMessageBox.Show(this,ex.Message,RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    private void ImportCsv()
    {
        if(workbook is null)return;string? path=RTOpenFileDialog.Select(this,"CSV|*.csv|Text|*.txt").FirstOrDefault();if(path is null)return;
        try{workbook.ImportCsv(path);}catch(Exception ex){RTMessageBox.Show(this,ex.Message,RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    private void ExportCsv()
    {
        if(workbook is null)return;string? path=RTSaveFileDialog.Select(this,"CSV|*.csv","sheet.csv");if(path is null)return;
        try{workbook.ExportActiveCsv(path);}catch(Exception ex){RTMessageBox.Show(this,ex.Message,RTLocalization.Text("Spreadsheet.Workbook","Workbook"),MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    private void SettingsChanged(object? s,EventArgs e)=>UpdateText();
    private void UpdateText()
    {
        add.Text=RTLocalization.Text("Spreadsheet.AddSheet","Add sheet");rename.Text=RTLocalization.Text("Spreadsheet.RenameSheet","Rename");remove.Text=RTLocalization.Text("Spreadsheet.DeleteSheet","Delete");
        save.Text=RTLocalization.Text("Spreadsheet.Save","Save");open.Text=RTLocalization.Text("Spreadsheet.Open","Open");
        importXlsx.Text=RTLocalization.Text("Spreadsheet.ImportXlsx","Import XLSX");exportXlsx.Text=RTLocalization.Text("Spreadsheet.ExportXlsx","Export XLSX");
        importCsv.Text=RTLocalization.Text("Spreadsheet.ImportCsv","Import CSV");exportCsv.Text=RTLocalization.Text("Spreadsheet.ExportCsv","Export CSV");
    }
    private void UpdateState()
    {
        bool attached=workbook is not null,has=workbook?.ActiveSheet is not null;add.Enabled=save.Enabled=open.Enabled=attached;rename.Enabled=remove.Enabled=importCsv.Enabled=exportCsv.Enabled=importXlsx.Enabled=exportXlsx.Enabled=has;active.Text=workbook?.ActiveSheet?.Name??"";
    }
    protected override void Dispose(bool disposing){if(disposing){Detach();RTSettings.Changed-=SettingsChanged;}base.Dispose(disposing);}
}
