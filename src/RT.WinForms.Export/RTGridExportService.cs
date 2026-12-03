using RT.WinForms.Grid;
namespace RT.WinForms.Export;
public static class RTGridExportService
{
    public static IReadOnlyList<RTGridColumn> VisibleColumns(RTGridControl grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).Select(c=>new RTGridColumn(c.Name,c.HeaderText,c.ValueType??typeof(string),c.Width)
        {
            MinimumWidth=c.MinimumWidth,Visible=c.Visible,Frozen=c.Frozen,ReadOnly=c.ReadOnly,Resizable=c.Resizable!=DataGridViewTriState.False,
            Format=c.DefaultCellStyle.Format,NullValue=c.DefaultCellStyle.NullValue,ToolTipText=c.ToolTipText,Alignment=c.DefaultCellStyle.Alignment,HeaderAlignment=c.HeaderCell.Style.Alignment
        }).ToArray();
    }
    private static IRTGridSource Source(RTGridControl grid)=>grid.Source??throw new InvalidOperationException("The grid has no data source.");
    public static void WriteCsv(Stream output,RTGridControl grid,RTExportOptions? options=null)=>RTGridExporter.WriteCsv(output,Source(grid),VisibleColumns(grid),options);
    public static void WriteXlsx(Stream output,RTGridControl grid,RTExportOptions? options=null)=>RTGridExporter.WriteXlsx(output,Source(grid),VisibleColumns(grid),options);
    public static void WritePdf(Stream output,RTGridControl grid,RTPdfExportOptions? options=null)=>RTPdfExporter.WritePdf(output,Source(grid),VisibleColumns(grid),options);
    public static void WriteRasterPdf(Stream output,RTGridControl grid,RTRasterPdfExportOptions? options=null)=>RTPdfGridExporter.WritePdf(output,Source(grid),VisibleColumns(grid),options);
    public static void WriteSearchablePdf(Stream output,RTGridControl grid,RTSearchablePdfExportOptions options)=>RTSearchablePdfExporter.WritePdf(output,Source(grid),VisibleColumns(grid),options);
    public static void WriteJson(Stream output,RTGridControl grid,RTJsonExportOptions? options=null)=>RTStructuredExporter.WriteJson(output,Source(grid),VisibleColumns(grid),options);
    public static void WriteHtml(Stream output,RTGridControl grid,RTHtmlExportOptions? options=null)=>RTStructuredExporter.WriteHtml(output,Source(grid),VisibleColumns(grid),options);
    public static void SaveCsv(string path,RTGridControl grid,RTExportOptions? options=null){using var stream=File.Create(path);WriteCsv(stream,grid,options);}
    public static void SaveXlsx(string path,RTGridControl grid,RTExportOptions? options=null){using var stream=File.Create(path);WriteXlsx(stream,grid,options);}
    public static void SavePdf(string path,RTGridControl grid,RTPdfExportOptions? options=null){using var stream=File.Create(path);WritePdf(stream,grid,options);}
    public static void SaveRasterPdf(string path,RTGridControl grid,RTRasterPdfExportOptions? options=null){using var stream=File.Create(path);WriteRasterPdf(stream,grid,options);}
    public static void SaveSearchablePdf(string path,RTGridControl grid,RTSearchablePdfExportOptions options){using var stream=File.Create(path);WriteSearchablePdf(stream,grid,options);}
    public static void SaveJson(string path,RTGridControl grid,RTJsonExportOptions? options=null){using var stream=File.Create(path);WriteJson(stream,grid,options);}
    public static void SaveHtml(string path,RTGridControl grid,RTHtmlExportOptions? options=null){using var stream=File.Create(path);WriteHtml(stream,grid,options);}
}
