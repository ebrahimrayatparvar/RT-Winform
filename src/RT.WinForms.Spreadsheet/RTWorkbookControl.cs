using System.ComponentModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using RT.WinForms.Controls;

namespace RT.WinForms.Spreadsheet;

public sealed record RTWorkbookSheet(string Name,RTSpreadsheetControl Spreadsheet);

public class RTWorkbookControl:UserControl
{
    private readonly RTTabControl tabs=new(){Dock=DockStyle.Fill,ShowCloseButtons=true,AllowTabReorder=true};
    private readonly List<RTWorkbookSheet> sheets=new();
    private readonly HashSet<(string Sheet,RTCellAddress Address)> externalEvaluation=new();

    [Browsable(false)]public IReadOnlyList<RTWorkbookSheet> Sheets=>sheets;
    [Browsable(false)]public RTWorkbookSheet? ActiveSheet=>tabs.SelectedIndex>=0&&tabs.SelectedIndex<sheets.Count?sheets.FirstOrDefault(x=>ReferenceEquals(x.Spreadsheet,tabs.SelectedTab?.Controls.Cast<Control>().FirstOrDefault())):null;
    [DefaultValue(false)]public bool AllowCloseLastSheet{get;set;}

    public event EventHandler? ActiveSheetChanged;
    public event EventHandler? WorkbookChanged;

    public RTWorkbookControl()
    {
        Controls.Add(tabs);tabs.SelectedIndexChanged+=(_,_)=>ActiveSheetChanged?.Invoke(this,EventArgs.Empty);
        tabs.TabClosing+=Closing;tabs.TabsReordered+=(_,_)=>SyncOrderFromTabs();
        AddSheet("Sheet1");
    }

    public RTWorkbookSheet AddSheet(string? name=null)
    {
        string final=UniqueName(string.IsNullOrWhiteSpace(name)?"Sheet"+(sheets.Count+1):name.Trim());
        var sheet=new RTSpreadsheetControl{Dock=DockStyle.Fill};sheet.CellChanged+=SheetCellChanged;
        var page=new TabPage(final);page.Controls.Add(sheet);tabs.TabPages.Add(page);
        var item=new RTWorkbookSheet(final,sheet);sheets.Add(item);ConfigureResolvers();tabs.SelectedTab=page;WorkbookChanged?.Invoke(this,EventArgs.Empty);return item;
    }

    public bool RenameSheet(string current,string next)
    {
        int index=sheets.FindIndex(x=>x.Name.Equals(current,StringComparison.OrdinalIgnoreCase));if(index<0||string.IsNullOrWhiteSpace(next))return false;
        string name=next.Trim();if(sheets.Where((_,i)=>i!=index).Any(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase)))return false;
        var old=sheets[index];foreach(var item in sheets)item.Spreadsheet.Model.RenameExternalSheetReferences(old.Name,name);
        sheets[index]=old with{Name=name};tabs.TabPages[index].Text=name;ConfigureResolvers();RecalculateAll();WorkbookChanged?.Invoke(this,EventArgs.Empty);return true;
    }

    public bool RemoveSheet(string name)
    {
        int index=sheets.FindIndex(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));if(index<0)return false;if(sheets.Count==1&&!AllowCloseLastSheet)return false;
        var page=tabs.TabPages[index];var item=sheets[index];foreach(var other in sheets)if(!ReferenceEquals(other,item))other.Spreadsheet.Model.RemoveExternalSheetReferences(item.Name);
        tabs.TabPages.RemoveAt(index);sheets.RemoveAt(index);item.Spreadsheet.CellChanged-=SheetCellChanged;item.Spreadsheet.Dispose();page.Dispose();ConfigureResolvers();RecalculateAll();WorkbookChanged?.Invoke(this,EventArgs.Empty);
        if(sheets.Count==0&& !AllowCloseLastSheet)AddSheet("Sheet1");return true;
    }

    public bool SelectSheet(string name)
    {
        int index=sheets.FindIndex(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));if(index<0)return false;tabs.SelectedIndex=index;return true;
    }

    internal void ResetWorkbook()=>ClearAll();
    internal void EnsureWorkbookHasSheet(){if(sheets.Count==0)AddSheet("Sheet1");}

    public void SaveJson(string path)
    {
        var dto=new WorkbookDto(sheets.Select(s=>new SheetDto(s.Name,s.Spreadsheet.SheetRows,s.Spreadsheet.SheetColumns,
            s.Spreadsheet.Model.StoredCells().Select(c=>CellDto.From(c.Address,c.RawValue,c.Formula,s.Spreadsheet.Model.GetStyle(c.Address),s.Spreadsheet.Model.GetValidation(c.Address))).ToArray(),s.Spreadsheet.ConditionalRules.ToArray(),s.Spreadsheet.MergedRanges.Select(r=>r.ToString()).ToArray(),s.Spreadsheet.Protection,s.Spreadsheet.CaptureViewState(),s.Spreadsheet.Model.StoredMetadata().Select(x=>new CellMetadataDto(x.Address.ToString(),x.Note,x.Hyperlink)).ToArray(),s.Spreadsheet.Model.NamedRanges.Select(n=>new NamedRangeDto(n.Key,n.Value.ToString())).ToArray())).ToArray());
        var full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,JsonSerializer.Serialize(dto,new JsonSerializerOptions{WriteIndented=true}));
    }

    public void LoadJson(string path)
    {
        var dto=JsonSerializer.Deserialize<WorkbookDto>(File.ReadAllText(path))??throw new FormatException("Invalid workbook.");
        if(dto.Sheets is null||dto.Sheets.Length==0)throw new FormatException("Workbook has no sheets.");
        ClearAll();
        foreach(var sheetDto in dto.Sheets)
        {
            var sheet=AddSheet(sheetDto.Name);sheet.Spreadsheet.SheetRows=Math.Clamp(sheetDto.Rows,1,1_048_576);sheet.Spreadsheet.SheetColumns=Math.Clamp(sheetDto.Columns,1,16_384);
            foreach(var cell in sheetDto.Cells??Array.Empty<CellDto>())
            {
                if(!RTCellAddress.TryParse(cell.Address,out var address))continue;
                if(!string.IsNullOrWhiteSpace(cell.Formula))sheet.Spreadsheet.Model.SetFormula(address,cell.Formula);
                else sheet.Spreadsheet.Model.SetValue(address,cell.ToValue());
                if(cell.Style is not null)sheet.Spreadsheet.Model.SetStyle(address,cell.Style);
                if(cell.Validation is not null)sheet.Spreadsheet.Model.SetValidation(address,cell.Validation);
            }
            sheet.Spreadsheet.SetConditionalRules(sheetDto.ConditionalRules??Array.Empty<RTSpreadsheetConditionalRule>());
            sheet.Spreadsheet.SetMergedRanges((sheetDto.MergedRanges??Array.Empty<string>()).Select(x=>RTCellRange.TryParse(x,out var range)?range:(RTCellRange?)null).Where(x=>x is not null).Select(x=>x!.Value));
            sheet.Spreadsheet.RestoreProtection(sheetDto.Protection);
            sheet.Spreadsheet.RestoreViewState(sheetDto.ViewState);
            foreach(var metadata in sheetDto.Metadata??Array.Empty<CellMetadataDto>())if(RTCellAddress.TryParse(metadata.Address,out var ma)){sheet.Spreadsheet.Model.SetNote(ma,metadata.Note);sheet.Spreadsheet.Model.SetHyperlink(ma,metadata.Hyperlink);}
            foreach(var named in sheetDto.NamedRanges??Array.Empty<NamedRangeDto>())if(RTCellRange.TryParse(named.Range,out var nr))try{sheet.Spreadsheet.Model.DefineName(named.Name,nr);}catch(ArgumentException){}
            sheet.Spreadsheet.Model.AcceptChanges();
        }
        if(sheets.Count>0)tabs.SelectedIndex=0;WorkbookChanged?.Invoke(this,EventArgs.Empty);
    }

    public void ExportActiveCsv(string path,char separator=',')
    {
        var sheet=ActiveSheet??throw new InvalidOperationException("No active sheet.");int rows=Math.Max(1,sheet.Spreadsheet.Model.UsedRowCount),cols=Math.Max(1,sheet.Spreadsheet.Model.UsedColumnCount);
        using var writer=new StreamWriter(path,false,new UTF8Encoding(true));
        for(int r=0;r<rows;r++)
        {
            var values=new string[cols];for(int c=0;c<cols;c++)values[c]=Csv(Convert.ToString(sheet.Spreadsheet.GetCell(r,c),CultureInfo.CurrentCulture)??"",separator);
            writer.WriteLine(string.Join(separator,values));
        }
    }

    public void ImportCsv(string path,string? sheetName=null,char separator=',')
    {
        var sheet=sheetName is null?ActiveSheet:sheets.FirstOrDefault(x=>x.Name.Equals(sheetName,StringComparison.OrdinalIgnoreCase));
        sheet??=AddSheet(sheetName);
        int row=0;foreach(var line in File.ReadLines(path))
        {
            var values=ParseCsv(line,separator);for(int col=0;col<values.Count;col++)sheet.Spreadsheet.SetCell(row,col,values[col]);row++;if(row>=sheet.Spreadsheet.SheetRows)break;
        }
        WorkbookChanged?.Invoke(this,EventArgs.Empty);
    }

    private void SheetCellChanged(object? sender,EventArgs e){RecalculateAll(sender as RTSpreadsheetControl);WorkbookChanged?.Invoke(this,EventArgs.Empty);}
    private void ConfigureResolvers()
    {
        foreach(var sheet in sheets)
        {
            sheet.Spreadsheet.Model.ExternalCellResolver=(name,address)=>ResolveExternalCell(name,address);
            sheet.Spreadsheet.Model.ExternalRangeResolver=(name,range)=>ResolveExternalRange(name,range);
        }
    }
    private object? ResolveExternalCell(string sheetName,RTCellAddress address)
    {
        var sheet=sheets.FirstOrDefault(x=>x.Name.Equals(sheetName,StringComparison.OrdinalIgnoreCase))??throw new FormatException("Unknown sheet: "+sheetName);
        var key=(sheet.Name,address);if(!externalEvaluation.Add(key))throw new RTCircularFormulaException("Cross-sheet circular reference detected at "+sheet.Name+"!"+address+".");
        try{return sheet.Spreadsheet.Model.GetValue(address);}finally{externalEvaluation.Remove(key);}
    }
    private IEnumerable<object?> ResolveExternalRange(string sheetName,RTCellRange range)
    {
        for(int row=range.FirstRow;row<=range.LastRow;row++)for(int col=range.FirstColumn;col<=range.LastColumn;col++)yield return ResolveExternalCell(sheetName,new(row,col));
    }
    private void RecalculateAll(RTSpreadsheetControl? except=null){foreach(var sheet in sheets)if(!ReferenceEquals(sheet.Spreadsheet,except))sheet.Spreadsheet.Model.Recalculate();}

    private void Closing(object? sender,RTTabClosingEventArgs e)
    {
        if(sheets.Count==1&&!AllowCloseLastSheet){e.Cancel=true;return;}
        var sheet=sheets.FirstOrDefault(x=>ReferenceEquals(x.Spreadsheet,e.Page.Controls.Cast<Control>().FirstOrDefault()));
        if(sheet is not null){foreach(var other in sheets)if(!ReferenceEquals(other,sheet))other.Spreadsheet.Model.RemoveExternalSheetReferences(sheet.Name);sheet.Spreadsheet.CellChanged-=SheetCellChanged;sheets.Remove(sheet);ConfigureResolvers();RecalculateAll();}WorkbookChanged?.Invoke(this,EventArgs.Empty);
    }

    private void SyncOrderFromTabs()
    {
        var ordered=new List<RTWorkbookSheet>();
        foreach(TabPage page in tabs.TabPages)if(page.Controls.Count>0&&page.Controls[0] is RTSpreadsheetControl spreadsheet){var item=sheets.FirstOrDefault(x=>ReferenceEquals(x.Spreadsheet,spreadsheet));if(item is not null)ordered.Add(item);}
        if(ordered.Count==sheets.Count){sheets.Clear();sheets.AddRange(ordered);WorkbookChanged?.Invoke(this,EventArgs.Empty);}
    }

    private string UniqueName(string candidate)
    {
        if(!sheets.Any(x=>x.Name.Equals(candidate,StringComparison.OrdinalIgnoreCase)))return candidate;
        int n=2;while(sheets.Any(x=>x.Name.Equals(candidate+" ("+n+")",StringComparison.OrdinalIgnoreCase)))n++;return candidate+" ("+n+")";
    }

    private void ClearAll()
    {
        foreach(var sheet in sheets){sheet.Spreadsheet.CellChanged-=SheetCellChanged;sheet.Spreadsheet.Dispose();}sheets.Clear();externalEvaluation.Clear();
        while(tabs.TabPages.Count>0){var page=tabs.TabPages[0];tabs.TabPages.RemoveAt(0);page.Dispose();}
    }

    private static string Csv(string value,char separator)
    {
        if(value.Contains(separator)||value.Contains('"')||value.Contains('\n')||value.Contains('\r'))
            return "\""+value.Replace("\"","\"\"")+"\"";
        return value;
    }
    private static List<string> ParseCsv(string line,char separator)
    {
        var result=new List<string>();var b=new StringBuilder();bool quoted=false;
        for(int i=0;i<line.Length;i++){char ch=line[i];if(ch=='"'){if(quoted&&i+1<line.Length&&line[i+1]=='"'){b.Append('"');i++;}else quoted=!quoted;}else if(ch==separator&&!quoted){result.Add(b.ToString());b.Clear();}else b.Append(ch);}result.Add(b.ToString());return result;
    }

    protected override void Dispose(bool disposing){if(disposing)ClearAll();base.Dispose(disposing);}

    private sealed record WorkbookDto(SheetDto[] Sheets);
    private sealed record SheetDto(string Name,int Rows,int Columns,CellDto[] Cells,RTSpreadsheetConditionalRule[]? ConditionalRules,string[]? MergedRanges,RTSpreadsheetProtectionState? Protection,RTSpreadsheetViewState? ViewState,CellMetadataDto[]? Metadata,NamedRangeDto[]? NamedRanges);
    private sealed record CellMetadataDto(string Address,string? Note,string? Hyperlink);
    private sealed record NamedRangeDto(string Name,string Range);
    private sealed record CellDto(string Address,string? Formula,string? Type,string? Value,RTSpreadsheetCellStyle? Style,RTSpreadsheetValidation? Validation)
    {
        public static CellDto From(RTCellAddress address,object? value,string? formula,RTSpreadsheetCellStyle? style,RTSpreadsheetValidation? validation)
        {
            if(formula is not null)return new(address.ToString(),formula,null,null,style,validation);
            return value switch{
                null=>new(address.ToString(),null,null,null,style,validation),
                DateTime d=>new(address.ToString(),null,"DateTime",d.ToString("O",CultureInfo.InvariantCulture),style,validation),
                DateOnly d=>new(address.ToString(),null,"DateOnly",d.ToString("O",CultureInfo.InvariantCulture),style,validation),
                bool b=>new(address.ToString(),null,"Boolean",b.ToString(CultureInfo.InvariantCulture),style,validation),
                byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal=>new(address.ToString(),null,"Number",Convert.ToString(value,CultureInfo.InvariantCulture),style,validation),
                _=>new(address.ToString(),null,"String",Convert.ToString(value,CultureInfo.CurrentCulture),style,validation)
            };
        }
        public object? ToValue()=>Type switch{
            null=>null,
            "DateTime"=>DateTime.Parse(Value!,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind),
            "DateOnly"=>DateOnly.Parse(Value!,CultureInfo.InvariantCulture),
            "Boolean"=>bool.Parse(Value!),
            "Number"=>decimal.Parse(Value!,NumberStyles.Number,CultureInfo.InvariantCulture),
            _=>Value
        };
    }
}
