using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public class RTSpreadsheetControl:UserControl
{
    private readonly DataGridView grid=new();
    private readonly RTTextBox nameBox=new(){Width=72,ReadOnly=true};
    private readonly RTRoundedTextEdit formulaBar=new(){Dock=DockStyle.Fill,PlaceholderText="Value or =formula"};
    private readonly RTPanel bar=new(){Dock=DockStyle.Top,Height=40,Padding=new Padding(5)};
    private readonly RTSpreadsheetModel model=new();
    private int rows=500,columns=26;
    private bool syncingFormula;
    private readonly Dictionary<FontStyle,Font> styleFonts=new();
    private int frozenRowCount,frozenColumnCount;
    private readonly List<RTSpreadsheetConditionalRule> conditionalRules=new();
    private readonly List<RTCellRange> mergedRanges=new();
    private RTSpreadsheetProtectionState protection=new();
    private readonly HashSet<int> filterHiddenRows=new();
    private RTCellRange? activeFilterRange;
    private RTSpreadsheetFilter[] activeFilters=Array.Empty<RTSpreadsheetFilter>();
    private bool activeFilterHasHeader=true;

    [DefaultValue(500)]public int SheetRows{get=>rows;set{if(value<1||value>1_048_576)throw new ArgumentOutOfRangeException(nameof(value));rows=value;ApplyDimensions();}}
    [DefaultValue(26)]public int SheetColumns{get=>columns;set{if(value<1||value>16_384)throw new ArgumentOutOfRangeException(nameof(value));columns=value;ApplyDimensions();}}
    [DefaultValue(true)]public bool ShowFormulaBar{get=>bar.Visible;set=>bar.Visible=value;}
    [Browsable(false)]public RTSpreadsheetModel Model=>model;
    [Browsable(false)]public RTCellAddress? CurrentAddress=>grid.CurrentCell is null?null:new(grid.CurrentCell.RowIndex,grid.CurrentCell.ColumnIndex);
    [Browsable(false)]public RTCellRange? SelectedRange
    {
        get
        {
            var cells=grid.SelectedCells.Cast<DataGridViewCell>().ToArray();if(cells.Length==0)return null;
            return new RTCellRange(new(cells.Min(x=>x.RowIndex),cells.Min(x=>x.ColumnIndex)),new(cells.Max(x=>x.RowIndex),cells.Max(x=>x.ColumnIndex)));
        }
    }
    [Browsable(false)]public DataGridView Grid=>grid;
    [Browsable(false)]public IReadOnlyList<RTSpreadsheetConditionalRule> ConditionalRules=>conditionalRules;
    [Browsable(false)]public IReadOnlyList<RTCellRange> MergedRanges=>mergedRanges;
    [Browsable(false)]public RTSpreadsheetProtectionState Protection=>protection;
    [Browsable(false)]public bool IsProtected=>protection.Enabled;
    [Browsable(false)]public IReadOnlyList<RTSpreadsheetFilter> ActiveFilters=>activeFilters;
    [Browsable(false)]public RTCellRange? ActiveFilterRange=>activeFilterRange;
    [Browsable(false)]public bool ActiveFilterHasHeader=>activeFilterHasHeader;
    public event EventHandler? ProtectionChanged;

    public event EventHandler? SelectionChanged;
    public event EventHandler? CellChanged;
    public event EventHandler<RTSpreadsheetHyperlinkEventArgs>? HyperlinkActivated;

    public RTSpreadsheetControl()
    {
        grid.Dock=DockStyle.Fill;grid.VirtualMode=true;grid.AllowUserToAddRows=false;grid.AllowUserToDeleteRows=false;grid.AllowUserToOrderColumns=false;
        grid.RowHeadersVisible=true;grid.RowHeadersWidth=56;grid.ColumnHeadersHeight=34;grid.SelectionMode=DataGridViewSelectionMode.CellSelect;
        grid.MultiSelect=true;grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;grid.ClipboardCopyMode=DataGridViewClipboardCopyMode.Disable;
        grid.CellValueNeeded+=ValueNeeded;grid.CellValuePushed+=ValuePushed;grid.CellFormatting+=Formatting;grid.CellBeginEdit+=BeginEdit;grid.CellValidating+=CellValidating;grid.EditingControlShowing+=EditingControlShowing;
        grid.SelectionChanged+=GridSelectionChanged;grid.KeyDown+=GridKeyDown;grid.RowPostPaint+=RowPostPaint;grid.CellMouseDown+=CellMouseDown;grid.CellDoubleClick+=CellDoubleClick;grid.CellToolTipTextNeeded+=CellToolTipTextNeeded;grid.CellPainting+=CellPainting;grid.Paint+=GridPaint;grid.Scroll+=(_,_)=>grid.Invalidate();grid.ColumnWidthChanged+=(_,_)=>grid.Invalidate();grid.RowHeightChanged+=(_,_)=>grid.Invalidate();grid.DataError+=(_,e)=>e.ThrowException=false;
        formulaBar.KeyDown+=FormulaKeyDown;formulaBar.TextChanged+=(_,_)=>{if(!syncingFormula&&CurrentAddress is RTCellAddress)formulaBar.Invalid=false;};
        bar.Controls.Add(formulaBar);bar.Controls.Add(nameBox);nameBox.Dock=DockStyle.Left;
        Controls.Add(grid);Controls.Add(bar);
        model.Changed+=ModelChanged;RTThemeManager.Changed+=ThemeChanged;RTCalendar.Changed+=CalendarChanged;
        ApplyDimensions();ApplyTheme();
    }

    private void ApplyDimensions()
    {
        if(grid.IsDisposed)return;grid.SuspendLayout();
        try
        {
            while(grid.Columns.Count<columns){int i=grid.Columns.Count;grid.Columns.Add(new DataGridViewTextBoxColumn{Name=RTCellAddress.ColumnName(i),HeaderText=RTCellAddress.ColumnName(i),Width=96,SortMode=DataGridViewColumnSortMode.NotSortable});}
            while(grid.Columns.Count>columns)grid.Columns.RemoveAt(grid.Columns.Count-1);
            grid.RowCount=rows;
        }
        finally{grid.ResumeLayout();}
    }

    public void SetCell(int row,int column,object? value)
    {
        var address=new RTCellAddress(row,column);
        if(value is string s&&s.StartsWith("=",StringComparison.Ordinal))model.SetFormula(address,s);else model.SetValue(address,value);
    }
    public object? GetCell(int row,int column)=>model.GetValue(new(row,column));
    public string? GetFormula(int row,int column)=>model.GetFormula(new(row,column));
    public void ClearCell(int row,int column)=>model.Clear(new(row,column));
    public void SetCellNote(int row,int column,string? note)=>model.SetNote(new(row,column),note);
    public string? GetCellNote(int row,int column)=>model.GetNote(new(row,column));
    public void SetCellHyperlink(int row,int column,string? hyperlink)=>model.SetHyperlink(new(row,column),hyperlink);
    public string? GetCellHyperlink(int row,int column)=>model.GetHyperlink(new(row,column));
    public void SetCellStyle(int row,int column,RTSpreadsheetCellStyle? style){EnsureFormatAllowed();model.SetStyle(new(row,column),style);}
    public void SetCellValidation(int row,int column,RTSpreadsheetValidation? validation){EnsureFormatAllowed();model.SetValidation(new(row,column),validation);}
    public RTSpreadsheetValidation? GetCellValidation(int row,int column)=>model.GetValidation(new(row,column));
    public void ApplyValidationToSelection(RTSpreadsheetValidation? validation){EnsureFormatAllowed();foreach(DataGridViewCell cell in grid.SelectedCells)model.SetValidation(new(cell.RowIndex,cell.ColumnIndex),validation);grid.Invalidate();}
    public void SetConditionalRules(IEnumerable<RTSpreadsheetConditionalRule> rules){conditionalRules.Clear();conditionalRules.AddRange(rules??throw new ArgumentNullException(nameof(rules)));grid.Invalidate();}
    public void AddConditionalRule(RTSpreadsheetConditionalRule rule){ArgumentNullException.ThrowIfNull(rule);conditionalRules.Add(rule);grid.Invalidate();}
    public void ClearConditionalRules(){conditionalRules.Clear();grid.Invalidate();}
    public bool MergeSelection()
    {
        EnsureFormatAllowed();if(SelectedRange is not RTCellRange range||range.Start.Equals(range.End))return false;return Merge(range);
    }
    public bool Merge(RTCellRange range)
    {
        EnsureFormatAllowed();ValidateRange(range);if(mergedRanges.Any(existing=>RangesOverlap(existing,range)))return false;
        mergedRanges.Add(range);grid.Invalidate();CellChanged?.Invoke(this,EventArgs.Empty);return true;
    }
    public bool UnmergeAt(RTCellAddress address)
    {
        EnsureFormatAllowed();int index=mergedRanges.FindIndex(r=>r.Contains(address));if(index<0)return false;mergedRanges.RemoveAt(index);grid.Invalidate();CellChanged?.Invoke(this,EventArgs.Empty);return true;
    }
    public void Protect(string? password=null,bool allowFormatCells=false,bool allowStructure=false)
    {
        protection=RTSpreadsheetProtectionState.Create(password,allowFormatCells,allowStructure);grid.Invalidate();ProtectionChanged?.Invoke(this,EventArgs.Empty);
    }
    public bool Unprotect(string? password=null)
    {
        if(!protection.Enabled)return true;if(!protection.Verify(password))return false;protection=new();grid.Invalidate();ProtectionChanged?.Invoke(this,EventArgs.Empty);return true;
    }
    internal void RestoreProtection(RTSpreadsheetProtectionState? state){protection=state??new();grid.Invalidate();ProtectionChanged?.Invoke(this,EventArgs.Empty);}
    public bool IsCellLocked(RTCellAddress address)=>model.GetStyle(address)?.Locked??true;
    private void EnsureFormatAllowed(){if(IsProtected&&!protection.AllowFormatCells)throw new InvalidOperationException("The protected sheet does not allow cell formatting.");}
    private void EnsureStructureAllowed(){if(IsProtected&&!protection.AllowStructure)throw new InvalidOperationException("The protected sheet does not allow structural changes.");}

    public void SetMergedRanges(IEnumerable<RTCellRange> ranges)
    {
        mergedRanges.Clear();foreach(var range in ranges??throw new ArgumentNullException(nameof(ranges))){ValidateRange(range);if(!mergedRanges.Any(existing=>RangesOverlap(existing,range)))mergedRanges.Add(range);}grid.Invalidate();
    }
    private void ValidateRange(RTCellRange range){if(range.FirstRow<0||range.LastRow>=rows||range.FirstColumn<0||range.LastColumn>=columns)throw new ArgumentOutOfRangeException(nameof(range));}
    private static bool RangesOverlap(RTCellRange a,RTCellRange b)=>a.FirstRow<=b.LastRow&&a.LastRow>=b.FirstRow&&a.FirstColumn<=b.LastColumn&&a.LastColumn>=b.FirstColumn;
    public RTSpreadsheetCellStyle? GetCellStyle(int row,int column)=>model.GetStyle(new(row,column));
    public void ApplyStyleToSelection(RTSpreadsheetCellStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);EnsureFormatAllowed();using(model.BeginBatch())foreach(DataGridViewCell cell in grid.SelectedCells)model.SetStyle(new(cell.RowIndex,cell.ColumnIndex),style);
        grid.Invalidate();
    }
    public void ClearStyleFromSelection(){EnsureFormatAllowed();using(model.BeginBatch())foreach(DataGridViewCell cell in grid.SelectedCells)model.ClearStyle(new(cell.RowIndex,cell.ColumnIndex));grid.Invalidate();}
    public void UpdateSelectionStyle(Func<RTSpreadsheetCellStyle,RTSpreadsheetCellStyle> update)
    {
        ArgumentNullException.ThrowIfNull(update);EnsureFormatAllowed();using(model.BeginBatch())foreach(DataGridViewCell cell in grid.SelectedCells){var address=new RTCellAddress(cell.RowIndex,cell.ColumnIndex);model.SetStyle(address,update(model.GetStyle(address)??new RTSpreadsheetCellStyle()));}grid.Invalidate();
    }
    public RTSpreadsheetViewState CaptureViewState()
    {
        var cols=grid.Columns.Cast<DataGridViewColumn>().Select(col=>new RTSpreadsheetColumnView(col.Index,col.Width,col.Visible)).ToArray();
        var hiddenRows=new List<int>();for(int row=0;row<grid.RowCount;row++)if(!grid.Rows[row].Visible&&!filterHiddenRows.Contains(row))hiddenRows.Add(row);
        return new RTSpreadsheetViewState(frozenRowCount,frozenColumnCount,cols,hiddenRows.ToArray(),activeFilterRange?.ToString(),activeFilters.ToArray(),activeFilterHasHeader);
    }

    public void RestoreViewState(RTSpreadsheetViewState? state)
    {
        if(state is null)return;ClearFilters();
        foreach(var col in state.Columns??Array.Empty<RTSpreadsheetColumnView>())
        {
            if(col.Index<0||col.Index>=grid.Columns.Count)continue;grid.Columns[col.Index].Width=Math.Clamp(col.Width,20,4000);grid.Columns[col.Index].Visible=col.Visible;
        }
        if(grid.Columns.Count>0&&grid.Columns.Cast<DataGridViewColumn>().All(x=>!x.Visible))grid.Columns[0].Visible=true;
        for(int row=0;row<grid.RowCount;row++)if(!grid.Rows[row].Visible)grid.Rows[row].Visible=true;
        foreach(int row in state.HiddenRows??Array.Empty<int>())if(row>=0&&row<grid.RowCount)grid.Rows[row].Visible=false;
        FreezePanes(Math.Clamp(state.FrozenRows,0,rows),Math.Clamp(state.FrozenColumns,0,columns));
        if(!string.IsNullOrWhiteSpace(state.FilterRange)&&RTCellRange.TryParse(state.FilterRange,out var range))
        {
            try{ApplyFilters(range,state.Filters??Array.Empty<RTSpreadsheetFilter>(),state.FilterHasHeader);}catch(ArgumentOutOfRangeException){}
        }
        EnsureCurrentCellVisible();grid.Invalidate();
    }

    public void SortSelection(bool descending=false,bool hasHeader=true,int? keyColumn=null)
    {
        if(SelectedRange is not RTCellRange range)throw new InvalidOperationException("Select a range to sort.");
        SortRange(range,keyColumn??CurrentAddress?.Column??range.FirstColumn,descending,hasHeader);
    }
    public void SortRange(RTCellRange range,int keyColumn,bool descending=false,bool hasHeader=true)
    {
        if(mergedRanges.Any(m=>RangesOverlap(m,range)))throw new InvalidOperationException("Unmerge cells that overlap the sort range before sorting.");
        model.SortRows(range,keyColumn,descending,hasHeader);grid.Invalidate();CellChanged?.Invoke(this,EventArgs.Empty);
    }
    public void ApplyFilters(RTCellRange range,IEnumerable<RTSpreadsheetFilter> filters,bool hasHeader=true)
    {
        ValidateRange(range);ClearFilters();activeFilterRange=range;activeFilters=filters?.ToArray()??throw new ArgumentNullException(nameof(filters));activeFilterHasHeader=hasHeader;
        foreach(var filter in activeFilters)if(filter.Column<range.FirstColumn||filter.Column>range.LastColumn)throw new ArgumentOutOfRangeException(nameof(filters),"Filter column is outside the range.");
        int first=range.FirstRow+(hasHeader?1:0);
        for(int row=first;row<=range.LastRow;row++)
        {
            bool visible=activeFilters.All(filter=>filter.Matches(model.GetValue(new(row,filter.Column))));
            if(!visible&&grid.Rows[row].Visible){grid.Rows[row].Visible=false;filterHiddenRows.Add(row);}
        }
        EnsureCurrentCellVisible();grid.Invalidate();
    }
    public void ClearFilters()
    {
        foreach(int row in filterHiddenRows)if(row>=0&&row<grid.RowCount)grid.Rows[row].Visible=true;
        filterHiddenRows.Clear();activeFilters=Array.Empty<RTSpreadsheetFilter>();activeFilterRange=null;activeFilterHasHeader=true;EnsureCurrentCellVisible();grid.Invalidate();
    }
    private void EnsureCurrentCellVisible()
    {
        if(grid.CurrentCell is null||grid.CurrentCell.RowIndex<0||grid.Rows[grid.CurrentCell.RowIndex].Visible)return;
        for(int row=0;row<grid.RowCount;row++)if(grid.Rows[row].Visible){grid.CurrentCell=grid[Math.Min(grid.CurrentCell.ColumnIndex,grid.Columns.Count-1),row];return;}
    }

    public void InsertRows(int index,int count=1)
    {
        EnsureStructureAllowed();if(index<0||index>rows||count<1||rows+count>1_048_576)throw new ArgumentOutOfRangeException();model.InsertRows(index,count);RemapFilterRows(index,count,false);RemapVisualRangesRows(index,count,false);rows+=count;ApplyDimensions();grid.Invalidate();
    }
    public void DeleteRows(int index,int count=1)
    {
        EnsureStructureAllowed();if(index<0||count<1||index+count>rows||rows-count<1)throw new ArgumentOutOfRangeException();model.DeleteRows(index,count);RemapFilterRows(index,count,true);RemapVisualRangesRows(index,count,true);rows-=count;ApplyDimensions();grid.Invalidate();
    }
    public void InsertColumns(int index,int count=1)
    {
        EnsureStructureAllowed();if(index<0||index>columns||count<1||columns+count>16_384)throw new ArgumentOutOfRangeException();model.InsertColumns(index,count);RemapVisualRangesColumns(index,count,false);columns+=count;ApplyDimensions();RefreshColumnHeaders();grid.Invalidate();
    }
    public void DeleteColumns(int index,int count=1)
    {
        EnsureStructureAllowed();if(index<0||count<1||index+count>columns||columns-count<1)throw new ArgumentOutOfRangeException();model.DeleteColumns(index,count);RemapVisualRangesColumns(index,count,true);columns-=count;ApplyDimensions();RefreshColumnHeaders();grid.Invalidate();
    }
    private void RemapFilterRows(int index,int count,bool deleting)
    {
        var next=new HashSet<int>();int end=index+count;
        foreach(int row in filterHiddenRows)
        {
            if(!deleting)next.Add(row>=index?row+count:row);
            else if(row<index)next.Add(row);else if(row>=end)next.Add(row-count);
        }
        filterHiddenRows.Clear();foreach(int row in next)filterHiddenRows.Add(row);
        if(activeFilterRange is RTCellRange range&&TryShiftRange(range,index,count,deleting,true,out var shifted))activeFilterRange=shifted;else if(deleting)activeFilterRange=null;
    }

    private void RemapVisualRangesRows(int index,int count,bool deleting)
    {
        for(int i=mergedRanges.Count-1;i>=0;i--){if(!TryShiftRange(mergedRanges[i],index,count,deleting,true,out var next))mergedRanges.RemoveAt(i);else mergedRanges[i]=next;}
        for(int i=conditionalRules.Count-1;i>=0;i--)
        {
            if(!RTCellRange.TryParse(conditionalRules[i].Range,out var range)||!TryShiftRange(range,index,count,deleting,true,out var next)){if(deleting&&RTCellRange.TryParse(conditionalRules[i].Range,out _))conditionalRules.RemoveAt(i);continue;}
            conditionalRules[i]=conditionalRules[i] with{Range=next.ToString()};
        }
    }
    private void RemapVisualRangesColumns(int index,int count,bool deleting)
    {
        for(int i=mergedRanges.Count-1;i>=0;i--){if(!TryShiftRange(mergedRanges[i],index,count,deleting,false,out var next))mergedRanges.RemoveAt(i);else mergedRanges[i]=next;}
        for(int i=conditionalRules.Count-1;i>=0;i--)
        {
            if(!RTCellRange.TryParse(conditionalRules[i].Range,out var range)||!TryShiftRange(range,index,count,deleting,false,out var next)){if(deleting&&RTCellRange.TryParse(conditionalRules[i].Range,out _))conditionalRules.RemoveAt(i);continue;}
            conditionalRules[i]=conditionalRules[i] with{Range=next.ToString()};
        }
    }
    private static bool TryShiftRange(RTCellRange range,int index,int count,bool deleting,bool rows,out RTCellRange result)
    {
        int first=rows?range.FirstRow:range.FirstColumn,last=rows?range.LastRow:range.LastColumn,end=index+count;
        if(!deleting)
        {
            if(first>=index){first+=count;last+=count;}else if(last>=index)last+=count;
        }
        else
        {
            if(last<index){}
            else if(first>=end){first-=count;last-=count;}
            else
            {
                int removed=Math.Min(last,end-1)-Math.Max(first,index)+1;
                int remaining=(last-first+1)-Math.Max(0,removed);if(remaining<=0){result=default;return false;}
                if(first>=index)first=index;last=first+remaining-1;
            }
        }
        result=rows?new RTCellRange(new(first,range.FirstColumn),new(last,range.LastColumn)):new RTCellRange(new(range.FirstRow,first),new(range.LastRow,last));return true;
    }

    public void FreezePanes(int rowsToFreeze,int columnsToFreeze)
    {
        if(rowsToFreeze<0||rowsToFreeze>rows||columnsToFreeze<0||columnsToFreeze>columns)throw new ArgumentOutOfRangeException();
        for(int r=0;r<Math.Min(frozenRowCount,grid.RowCount);r++)grid.Rows[r].Frozen=false;
        for(int col=0;col<Math.Min(frozenColumnCount,grid.Columns.Count);col++)grid.Columns[col].Frozen=false;
        for(int r=0;r<rowsToFreeze;r++)grid.Rows[r].Frozen=true;for(int col=0;col<columnsToFreeze;col++)grid.Columns[col].Frozen=true;
        frozenRowCount=rowsToFreeze;frozenColumnCount=columnsToFreeze;
    }
    public void UnfreezePanes()=>FreezePanes(0,0);
    public void SetColumnVisible(int column,bool visible){if(column<0||column>=columns)throw new ArgumentOutOfRangeException(nameof(column));if(!visible&&grid.Columns.Cast<DataGridViewColumn>().Count(x=>x.Visible)<=1)throw new InvalidOperationException("At least one column must remain visible.");grid.Columns[column].Visible=visible;}
    public void SetRowVisible(int row,bool visible)
    {
        if(row<0||row>=rows)throw new ArgumentOutOfRangeException(nameof(row));
        if(!visible&&grid.CurrentCell?.RowIndex==row)
        {
            int next=-1;for(int i=0;i<rows;i++){if(i!=row&&grid.Rows[i].Visible){next=i;break;}}
            if(next<0)throw new InvalidOperationException("At least one visible row is required.");
            grid.CurrentCell=grid[grid.CurrentCell.ColumnIndex,next];
        }
        grid.Rows[row].Visible=visible;
    }
    private void RefreshColumnHeaders(){for(int i=0;i<grid.Columns.Count;i++){grid.Columns[i].Name=RTCellAddress.ColumnName(i);grid.Columns[i].HeaderText=RTCellAddress.ColumnName(i);}}

    public void SelectCell(RTCellAddress address)
    {
        if(address.Row<0||address.Row>=rows||address.Column<0||address.Column>=columns)throw new ArgumentOutOfRangeException(nameof(address));
        grid.CurrentCell=grid[address.Column,address.Row];grid.ClearSelection();grid.CurrentCell.Selected=true;
        if(address.Row>=0)grid.FirstDisplayedScrollingRowIndex=Math.Max(0,Math.Min(address.Row,rows-1));
        if(address.Column>=0)grid.FirstDisplayedScrollingColumnIndex=Math.Max(0,Math.Min(address.Column,columns-1));
    }

    public void CopySelection()
    {
        if(grid.SelectedCells.Count==0)return;
        int r1=grid.SelectedCells.Cast<DataGridViewCell>().Min(c=>c.RowIndex),r2=grid.SelectedCells.Cast<DataGridViewCell>().Max(c=>c.RowIndex);
        int c1=grid.SelectedCells.Cast<DataGridViewCell>().Min(c=>c.ColumnIndex),c2=grid.SelectedCells.Cast<DataGridViewCell>().Max(c=>c.ColumnIndex);
        var lines=new List<string>();
        for(int r=r1;r<=r2;r++)lines.Add(string.Join("	",Enumerable.Range(c1,c2-c1+1).Select(c=>EscapeClipboard(DisplayValue(new(r,c))))));
        Clipboard.SetText(string.Join(Environment.NewLine,lines));
    }

    public void PasteClipboard()
    {
        if(CurrentAddress is not RTCellAddress start||!Clipboard.ContainsText())return;
        var lines=Clipboard.GetText()
            .Replace("\r\n","\n",StringComparison.Ordinal)
            .Replace('\r','\n')
            .Split('\n');
        for(int r=0;r<lines.Length;r++)
        {
            if(lines[r].Length==0&&r==lines.Length-1)continue;
            var cells=lines[r].Split('	');
            for(int c=0;c<cells.Length;c++)
            {
                int row=start.Row+r,col=start.Column+c;if(row>=rows||col>=columns)continue;
                SetCell(row,col,ParseInput(cells[c]));
            }
        }
        grid.Invalidate();CellChanged?.Invoke(this,EventArgs.Empty);
    }

    public void FillDown()
    {
        var cells=grid.SelectedCells.Cast<DataGridViewCell>().ToArray();if(cells.Length<2)return;
        int c1=cells.Min(x=>x.ColumnIndex),c2=cells.Max(x=>x.ColumnIndex),r1=cells.Min(x=>x.RowIndex),r2=cells.Max(x=>x.RowIndex);
        using(model.BeginBatch())for(int c=c1;c<=c2;c++){var source=new RTCellAddress(r1,c);string? formula=model.GetFormula(source);object? raw=model.GetRawValue(source);for(int r=r1+1;r<=r2;r++){var target=new RTCellAddress(r,c);if(formula is not null)model.SetFormula(target,TranslateFormula(formula,r-r1,0));else model.SetValue(target,raw);}}
    }

    public void FillRight()
    {
        var cells=grid.SelectedCells.Cast<DataGridViewCell>().ToArray();if(cells.Length<2)return;
        int c1=cells.Min(x=>x.ColumnIndex),c2=cells.Max(x=>x.ColumnIndex),r1=cells.Min(x=>x.RowIndex),r2=cells.Max(x=>x.RowIndex);
        using(model.BeginBatch())for(int r=r1;r<=r2;r++){var source=new RTCellAddress(r,c1);string? formula=model.GetFormula(source);object? raw=model.GetRawValue(source);for(int c=c1+1;c<=c2;c++){var target=new RTCellAddress(r,c);if(formula is not null)model.SetFormula(target,TranslateFormula(formula,0,c-c1));else model.SetValue(target,raw);}}
    }

    private static string TranslateFormula(string formula,int rowDelta,int columnDelta)=>RTFormulaReferences.TranslateRelative(formula,rowDelta,columnDelta);

    private void ValueNeeded(object? sender,DataGridViewCellValueEventArgs e)
    {
        try{e.Value=model.GetValue(new(e.RowIndex,e.ColumnIndex));}
        catch(RTCircularFormulaException){e.Value="#CIRC!";}
        catch(DivideByZeroException){e.Value="#DIV/0!";}
        catch(FormatException) when(model.GetFormula(new(e.RowIndex,e.ColumnIndex))?.Contains("#REF!",StringComparison.Ordinal)==true){e.Value="#REF!";}
        catch(Exception){e.Value="#ERR!";}
    }

    private void ValuePushed(object? sender,DataGridViewCellValueEventArgs e)
    {
        var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);var input=e.Value;
        if(input is string text)input=ParseInput(text);
        if(input is string formula&&formula.StartsWith("=",StringComparison.Ordinal))model.SetFormula(address,formula);else model.SetValue(address,input);
        CellChanged?.Invoke(this,EventArgs.Empty);SyncFormulaBar();
    }

    private void Formatting(object? sender,DataGridViewCellFormattingEventArgs e)
    {
        var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);var merged=mergedRanges.FirstOrDefault(r=>r.Contains(address));
        if(!merged.Equals(default(RTCellRange))&&(address.Row!=merged.FirstRow||address.Column!=merged.FirstColumn)){e.Value="";e.FormattingApplied=true;}
        var style=model.GetStyle(address);
        if(e.Value is DateTime d){e.Value=RTCalendar.Format(d);e.FormattingApplied=true;}
        else if(e.Value is DateOnly day){e.Value=RTCalendar.Format(day.ToDateTime(TimeOnly.MinValue));e.FormattingApplied=true;}
        else if(e.Value is decimal or double or float)e.CellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        if(style is not null)ApplyCellStyle(e.CellStyle,style,e.Value);
        foreach(var rule in conditionalRules)
        {
            if(!rule.Matches(address,e.Value))continue;ApplyCellStyle(e.CellStyle,rule.Style,e.Value);if(rule.StopIfTrue)break;
        }
        if(model.GetHyperlink(address) is not null)
        {
            e.CellStyle.ForeColor=RTThemeManager.Current.Accent;
            var baseStyle=e.CellStyle.Font?.Style??FontStyle.Regular;e.CellStyle.Font=StyleFont(baseStyle|FontStyle.Underline);
        }
    }

    private void ApplyCellStyle(DataGridViewCellStyle target,RTSpreadsheetCellStyle style,object? value)
    {
        if(style.ForeColorArgb is int fore)target.ForeColor=Color.FromArgb(fore);
        if(style.BackColorArgb is int back)target.BackColor=Color.FromArgb(back);
        var fs=(style.Bold?FontStyle.Bold:0)|(style.Italic?FontStyle.Italic:0)|(style.Underline?FontStyle.Underline:0);
        if(fs!=FontStyle.Regular)target.Font=StyleFont(fs);
        if(style.Alignment!=DataGridViewContentAlignment.NotSet)target.Alignment=style.Alignment;
        if(style.Wrap)target.WrapMode=DataGridViewTriState.True;
        if(!string.IsNullOrWhiteSpace(style.NumberFormat)&&value is not DateTime&&value is not DateOnly)target.Format=style.NumberFormat;
    }

    private Font StyleFont(FontStyle style)
    {
        if(styleFonts.TryGetValue(style,out var cached)&&Math.Abs(cached.Size-Font.Size)<.01f&&cached.FontFamily.Name==Font.FontFamily.Name)return cached;
        if(styleFonts.Remove(style,out var old))old.Dispose();var created=new Font(Font,style);styleFonts[style]=created;return created;
    }

    private void CellToolTipTextNeeded(object? sender,DataGridViewCellToolTipTextNeededEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0)return;var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);var note=model.GetNote(address);var link=model.GetHyperlink(address);
        e.ToolTipText=note is null?link??"":link is null?note:note+Environment.NewLine+link;
    }

    private void CellDoubleClick(object? sender,DataGridViewCellEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0)return;var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);if(model.GetHyperlink(address) is not string link)return;
        HyperlinkActivated?.Invoke(this,new RTSpreadsheetHyperlinkEventArgs(address,link));
    }

    private void CellPainting(object? sender,DataGridViewCellPaintingEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0)return;var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);if(model.GetNote(address) is null)return;
        e.Paint(e.ClipBounds,e.PaintParts);int size=Math.Min(9,Math.Max(5,e.CellBounds.Height/3));
        Point[] points=RightToLeft==RightToLeft.Yes
            ?new[]{new Point(e.CellBounds.Left,e.CellBounds.Top),new Point(e.CellBounds.Left+size,e.CellBounds.Top),new Point(e.CellBounds.Left,e.CellBounds.Top+size)}
            :new[]{new Point(e.CellBounds.Right-1,e.CellBounds.Top),new Point(e.CellBounds.Right-size-1,e.CellBounds.Top),new Point(e.CellBounds.Right-1,e.CellBounds.Top+size)};
        using var brush=new SolidBrush(RTThemeManager.Profile.Palette.Danger);e.Graphics.FillPolygon(brush,points);e.Handled=true;
    }

    private void CellMouseDown(object? sender,DataGridViewCellMouseEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0)return;var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);var merged=mergedRanges.FirstOrDefault(r=>r.Contains(address));
        if(merged.Equals(default(RTCellRange)))return;var anchor=new RTCellAddress(merged.FirstRow,merged.FirstColumn);
        if(anchor.Equals(address))return;grid.CurrentCell=grid[anchor.Column,anchor.Row];grid.ClearSelection();
        for(int r=merged.FirstRow;r<=merged.LastRow;r++)for(int col=merged.FirstColumn;col<=merged.LastColumn;col++)grid[col,r].Selected=true;
    }

    private void GridPaint(object? sender,PaintEventArgs e)
    {
        if(mergedRanges.Count==0)return;var theme=RTThemeManager.Current;
        foreach(var range in mergedRanges)
        {
            Rectangle bounds=Rectangle.Empty;
            for(int r=range.FirstRow;r<=range.LastRow;r++)for(int col=range.FirstColumn;col<=range.LastColumn;col++)
            {
                if(!grid.Columns[col].Visible||!grid.Rows[r].Visible)continue;var cell=grid.GetCellDisplayRectangle(col,r,false);if(cell.Width<=0||cell.Height<=0)continue;bounds=bounds.IsEmpty?cell:Rectangle.Union(bounds,cell);
            }
            if(bounds.IsEmpty||!e.ClipRectangle.IntersectsWith(bounds))continue;
            var anchor=new RTCellAddress(range.FirstRow,range.FirstColumn);var style=model.GetStyle(anchor);Color back=style?.BackColorArgb is int ba?Color.FromArgb(ba):theme.Surface;Color fore=style?.ForeColorArgb is int fa?Color.FromArgb(fa):theme.Text;
            using var brush=new SolidBrush(back);using var pen=new Pen(theme.Border);e.Graphics.FillRectangle(brush,bounds);e.Graphics.DrawRectangle(pen,new Rectangle(bounds.X,bounds.Y,Math.Max(0,bounds.Width-1),Math.Max(0,bounds.Height-1)));
            string text=DisplayValue(anchor);var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
            if(style?.Alignment is DataGridViewContentAlignment.MiddleCenter or DataGridViewContentAlignment.TopCenter or DataGridViewContentAlignment.BottomCenter)flags=(flags&~(TextFormatFlags.Left|TextFormatFlags.Right))|TextFormatFlags.HorizontalCenter;
            else if(style?.Alignment is DataGridViewContentAlignment.MiddleRight or DataGridViewContentAlignment.TopRight or DataGridViewContentAlignment.BottomRight)flags=(flags&~TextFormatFlags.Left)|TextFormatFlags.Right;
            var font=style is null?grid.Font:StyleFont((style.Bold?FontStyle.Bold:0)|(style.Italic?FontStyle.Italic:0)|(style.Underline?FontStyle.Underline:0));
            TextRenderer.DrawText(e.Graphics,text,font,Rectangle.Inflate(bounds,-6,-2),fore,flags);
        }
    }

    private bool CanUserEdit(RTCellAddress address)=>!IsProtected||!IsCellLocked(address);
    private void CellValidating(object? sender,DataGridViewCellValidatingEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0||!grid.IsCurrentCellInEditMode)return;var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);object? input=ParseInput(Convert.ToString(e.FormattedValue)??"");
        if(model.TryValidate(address,input,out var error)){grid[e.ColumnIndex,e.RowIndex].ErrorText="";return;}
        e.Cancel=true;grid[e.ColumnIndex,e.RowIndex].ErrorText=error??"Invalid value.";
    }

    private void EditingControlShowing(object? sender,DataGridViewEditingControlShowingEventArgs e)
    {
        if(e.Control is not TextBox text||CurrentAddress is not RTCellAddress address)return;
        text.AutoCompleteMode=AutoCompleteMode.None;text.AutoCompleteSource=AutoCompleteSource.None;text.AutoCompleteCustomSource=null;
        if(model.GetValidation(address) is {Kind:RTSpreadsheetValidationKind.List,AllowedValues:{Count:>0} values})
        {
            var source=new AutoCompleteStringCollection();source.AddRange(values.ToArray());text.AutoCompleteCustomSource=source;text.AutoCompleteSource=AutoCompleteSource.CustomSource;text.AutoCompleteMode=AutoCompleteMode.SuggestAppend;
        }
    }

    private void BeginEdit(object? sender,DataGridViewCellCancelEventArgs e)
    {
        var address=new RTCellAddress(e.RowIndex,e.ColumnIndex);if(!CanUserEdit(address)){e.Cancel=true;return;}string? formula=model.GetFormula(address);
        BeginInvoke((Action)(()=>{if(grid.EditingControl is TextBox edit&&formula is not null){edit.Text="="+formula;edit.SelectAll();}}));
    }

    private void GridSelectionChanged(object? sender,EventArgs e){SyncFormulaBar();SelectionChanged?.Invoke(this,EventArgs.Empty);}
    private void SyncFormulaBar()
    {
        if(CurrentAddress is not RTCellAddress address){nameBox.Text="";return;}
        nameBox.Text=address.ToString();syncingFormula=true;
        try{formulaBar.Text=model.GetFormula(address) is string f?"="+f:Convert.ToString(model.GetRawValue(address),CultureInfo.CurrentCulture)??"";formulaBar.Invalid=false;}
        finally{syncingFormula=false;}
    }

    private void FormulaKeyDown(object? sender,KeyEventArgs e)
    {
        if(e.KeyCode!=Keys.Enter||CurrentAddress is not RTCellAddress address)return;e.SuppressKeyPress=true;if(!CanUserEdit(address)){formulaBar.Invalid=true;return;}
        try{SetCell(address.Row,address.Column,ParseInput(formulaBar.Text));formulaBar.Invalid=false;grid.InvalidateCell(address.Column,address.Row);CellChanged?.Invoke(this,EventArgs.Empty);}
        catch(Exception){formulaBar.Invalid=true;}
    }

    private void GridKeyDown(object? sender,KeyEventArgs e)
    {
        if(e.Control&&e.KeyCode==Keys.C){CopySelection();e.SuppressKeyPress=true;}
        else if(e.Control&&e.KeyCode==Keys.V){if(CanEditSelection())PasteClipboard();e.SuppressKeyPress=true;}
        else if(e.Control&&e.KeyCode==Keys.D){if(CanEditSelection())FillDown();e.SuppressKeyPress=true;}
        else if(e.Control&&e.KeyCode==Keys.R){if(CanEditSelection())FillRight();e.SuppressKeyPress=true;}
        else if(e.Control&&e.KeyCode==Keys.Z){model.Undo();e.SuppressKeyPress=true;}
        else if(e.Control&&e.KeyCode==Keys.Y){model.Redo();e.SuppressKeyPress=true;}
        else if(e.KeyCode==Keys.Delete){if(CanEditSelection())using(model.BeginBatch())foreach(DataGridViewCell cell in grid.SelectedCells)model.Clear(new(cell.RowIndex,cell.ColumnIndex));e.SuppressKeyPress=true;}
    }

    private bool CanEditSelection()=>grid.SelectedCells.Cast<DataGridViewCell>().All(cell=>CanUserEdit(new(cell.RowIndex,cell.ColumnIndex)));

    private static object? ParseInput(string text)
    {
        text=(text??"").Trim();if(text.Length==0)return null;if(text.StartsWith("="))return text;
        if(decimal.TryParse(text,NumberStyles.Number,CultureInfo.CurrentCulture,out var number))return number;
        if(bool.TryParse(text,out var boolean))return boolean;
        if(RTCalendar.TryParse(text,out var date))return date;
        return text;
    }

    private string DisplayValue(RTCellAddress address)
    {
        try
        {
            object? value=model.GetValue(address);return value switch{null=>"",DateTime d=>RTCalendar.Format(d),DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??"",_=>value.ToString()??""};
        }
        catch(RTCircularFormulaException){return "#CIRC!";}catch(DivideByZeroException){return "#DIV/0!";}catch(Exception){return "#ERR!";}
    }
    private static string EscapeClipboard(string value)=>value
        .Replace("\t"," ",StringComparison.Ordinal)
        .Replace("\r"," ",StringComparison.Ordinal)
        .Replace("\n"," ",StringComparison.Ordinal);

    private void RowPostPaint(object? sender,DataGridViewRowPostPaintEventArgs e)
    {
        var text=(e.RowIndex+1).ToString(CultureInfo.InvariantCulture);var header=new Rectangle(e.RowBounds.Left,e.RowBounds.Top,Math.Max(1,grid.RowHeadersWidth-4),e.RowBounds.Height);TextRenderer.DrawText(e.Graphics,text,grid.Font,header,RTThemeManager.Profile.Palette.MutedText,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
    }
    private void ModelChanged(object? s,EventArgs e){if(!IsDisposed)grid.Invalidate();}
    private void CalendarChanged(object? s,EventArgs e){grid.Invalidate();SyncFormulaBar();}
    protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ClearStyleFonts();if(!IsDisposed)grid.Invalidate();}
    private void ClearStyleFonts(){foreach(var f in styleFonts.Values)f.Dispose();styleFonts.Clear();}
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme()
    {
        var p=RTThemeManager.Profile;var t=p.Theme;BackColor=bar.BackColor=grid.BackgroundColor=t.Surface;ForeColor=t.Text;grid.GridColor=t.Border;grid.EnableHeadersVisualStyles=false;
        grid.DefaultCellStyle.BackColor=t.Surface;grid.DefaultCellStyle.ForeColor=t.Text;grid.DefaultCellStyle.SelectionBackColor=t.Accent;grid.DefaultCellStyle.SelectionForeColor=t.AccentText;
        grid.AlternatingRowsDefaultCellStyle.BackColor=p.Palette.SurfaceAlt;grid.ColumnHeadersDefaultCellStyle.BackColor=p.Palette.SurfaceAlt;grid.ColumnHeadersDefaultCellStyle.ForeColor=t.Text;grid.RowHeadersDefaultCellStyle.BackColor=p.Palette.SurfaceAlt;grid.RowHeadersDefaultCellStyle.ForeColor=t.Text;
        grid.RowTemplate.Height=Math.Max(26,p.Metrics.ControlHeight);grid.Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing){model.Changed-=ModelChanged;RTThemeManager.Changed-=ThemeChanged;RTCalendar.Changed-=CalendarChanged;ClearStyleFonts();}
        base.Dispose(disposing);
    }
}
