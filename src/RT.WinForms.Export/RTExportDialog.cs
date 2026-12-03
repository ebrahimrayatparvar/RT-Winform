using RT.WinForms.Controls;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Export;
public enum RTExportFormat{Csv,Xlsx,Pdf,RasterPdf,Json,Html}
public static class RTExportDialog
{
    public static bool Show(IWin32Window owner,RTGridControl grid,string suggestedName="export")
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(grid);
        using var form=new Form{Text=RTLocalization.Text("Export.Title","Export"),Width=430,Height=230,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        RTSettings.ApplyTo(form);var layout=new RTLayoutControl{Dock=DockStyle.Fill,Padding=new Padding(12)};
        var format=new RTComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTExportFormat>(),Width=180};
        var calendar=new RTComboBox{DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTExportDateMode>(),Width=220};
        var rtl=new RTCheckBox{Text=RTLocalization.Text("Export.Rtl","Right-to-left"),Checked=RTSettings.Current.RightToLeft,AutoSize=true};
        layout.AddField(RTLocalization.Text("Export.Format","Format"),format);layout.AddField(RTLocalization.Text("Export.DateMode","Date mode"),calendar);layout.AddField(string.Empty,rtl);
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};
        var export=new RTButton{Text=RTLocalization.Text("Export.Export","Export"),DialogResult=DialogResult.OK};var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        buttons.Controls.Add(export);buttons.Controls.Add(cancel);form.Controls.Add(layout);form.Controls.Add(buttons);form.AcceptButton=export;form.CancelButton=cancel;
        if(form.ShowDialog(owner)!=DialogResult.OK||format.SelectedItem is not RTExportFormat selected)return false;
        string ext=selected==RTExportFormat.RasterPdf?"pdf":selected.ToString().ToLowerInvariant();using var save=new SaveFileDialog{FileName=suggestedName+"."+ext,DefaultExt=ext,AddExtension=true,OverwritePrompt=true,Filter=selected switch{RTExportFormat.Csv=>"CSV (*.csv)|*.csv",RTExportFormat.Xlsx=>"Excel workbook (*.xlsx)|*.xlsx",RTExportFormat.Pdf=>"PDF (*.pdf)|*.pdf",RTExportFormat.RasterPdf=>"Raster PDF (*.pdf)|*.pdf",RTExportFormat.Json=>"JSON (*.json)|*.json",_=>"HTML (*.html)|*.html"}};
        if(save.ShowDialog(owner)!=DialogResult.OK)return false;var dateMode=calendar.SelectedItem is RTExportDateMode mode?mode:RTExportDateMode.DisplayCalendarText;
        using var stream=File.Create(save.FileName);
        switch(selected)
        {
            case RTExportFormat.Csv:RTGridExportService.WriteCsv(stream,grid,new RTExportOptions(dateMode));break;
            case RTExportFormat.Xlsx:RTGridExportService.WriteXlsx(stream,grid,new RTExportOptions(dateMode));break;
            case RTExportFormat.Pdf:RTGridExportService.WritePdf(stream,grid,new RTPdfExportOptions(Path.GetFileNameWithoutExtension(save.FileName),rtl.Checked));break;
            case RTExportFormat.RasterPdf:RTGridExportService.WriteRasterPdf(stream,grid,new RTRasterPdfExportOptions(Title:Path.GetFileNameWithoutExtension(save.FileName),RightToLeft:rtl.Checked));break;
            case RTExportFormat.Json:RTGridExportService.WriteJson(stream,grid,new RTJsonExportOptions(true,dateMode,true));break;
            case RTExportFormat.Html:RTGridExportService.WriteHtml(stream,grid,new RTHtmlExportOptions(Path.GetFileNameWithoutExtension(save.FileName),rtl.Checked,dateMode,true));break;
        }
        return true;
    }
}
