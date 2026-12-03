namespace RT.WinForms.Grid;

public sealed record RTComputedColumn(string Key,Type ValueType,Func<int,IRTGridSource,object?> Evaluate,bool Cache=true);

/// <summary>Adds unbound/computed values to any grid source without copying the underlying rows.</summary>
public sealed class RTComputedGridSource:IRTGridSource
{
    private readonly IRTGridSource inner;
    private readonly Dictionary<string,RTComputedColumn> columns;
    private readonly Dictionary<(int Row,string Column),object?> cache=new();

    public int RowCount=>inner.RowCount;
    public IReadOnlyCollection<RTComputedColumn> ComputedColumns=>columns.Values.ToArray();

    public RTComputedGridSource(IRTGridSource inner,IEnumerable<RTComputedColumn> computedColumns)
    {
        this.inner=inner??throw new ArgumentNullException(nameof(inner));
        columns=(computedColumns??throw new ArgumentNullException(nameof(computedColumns))).ToDictionary(x=>x.Key,StringComparer.Ordinal);
        if(columns.Count==0)throw new ArgumentException("At least one computed column is required.",nameof(computedColumns));
        if(columns.Values.Any(x=>string.IsNullOrWhiteSpace(x.Key)||x.ValueType is null||x.Evaluate is null))throw new ArgumentException("Invalid computed column.",nameof(computedColumns));
    }

    public object? GetValue(int row,string column)
    {
        if(row<0||row>=RowCount)throw new ArgumentOutOfRangeException(nameof(row));
        if(!columns.TryGetValue(column,out var computed))return inner.GetValue(row,column);
        if(!computed.Cache)return computed.Evaluate(row,inner);
        var key=(row,column);if(cache.TryGetValue(key,out var value))return value;
        value=computed.Evaluate(row,inner);cache[key]=value;return value;
    }

    public void Invalidate()=>cache.Clear();
    public void InvalidateRow(int row)
    {
        foreach(var key in cache.Keys.Where(x=>x.Row==row).ToArray())cache.Remove(key);
    }
    public void InvalidateColumn(string column)
    {
        foreach(var key in cache.Keys.Where(x=>x.Column==column).ToArray())cache.Remove(key);
    }

    public RTGridColumn[] ExtendColumns(IEnumerable<RTGridColumn> baseColumns,int defaultWidth=120)
    {
        var result=baseColumns.ToList();
        foreach(var computed in columns.Values)
        {
            if(result.Any(x=>x.Key==computed.Key))throw new InvalidOperationException("Computed column conflicts with an existing column: "+computed.Key);
            result.Add(new RTGridColumn(computed.Key,computed.Key,computed.ValueType,defaultWidth));
        }
        return result.ToArray();
    }
}

public sealed class RTSelectableGridSource:IRTGridSource
{
    public const string SelectionColumnKey="__rt_selected";
    private readonly IRTGridSource inner;
    private readonly Func<int,object> identity;
    private readonly HashSet<object> selected;

    public int RowCount=>inner.RowCount;
    public int SelectedCount=>selected.Count;
    public IReadOnlyCollection<object> SelectedKeys=>selected.ToArray();

    public event EventHandler? SelectionChanged;

    public RTSelectableGridSource(IRTGridSource inner,Func<int,object>? identity=null,IEqualityComparer<object>? comparer=null)
    {
        this.inner=inner??throw new ArgumentNullException(nameof(inner));
        this.identity=identity??(row=>row);
        selected=new HashSet<object>(comparer);
    }

    public object? GetValue(int row,string column)=>column==SelectionColumnKey?IsSelected(row):inner.GetValue(row,column);
    public bool IsSelected(int row)=>selected.Contains(Key(row));

    public void SetSelected(int row,bool value)
    {
        var key=Key(row);bool changed=value?selected.Add(key):selected.Remove(key);if(changed)SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    public void Toggle(int row)=>SetSelected(row,!IsSelected(row));

    public void SelectAll()
    {
        bool changed=false;for(int row=0;row<RowCount;row++)changed|=selected.Add(Key(row));
        if(changed)SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    public void ClearSelection()
    {
        if(selected.Count==0)return;selected.Clear();SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    public void Invert()
    {
        for(int row=0;row<RowCount;row++){var key=Key(row);if(!selected.Remove(key))selected.Add(key);}
        SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    public void RetainVisible()
    {
        var visible=Enumerable.Range(0,RowCount).Select(Key).ToHashSet(selected.Comparer);
        if(selected.RemoveWhere(key=>!visible.Contains(key))>0)SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    private object Key(int row)
    {
        if(row<0||row>=RowCount)throw new ArgumentOutOfRangeException(nameof(row));
        return identity(row)??throw new InvalidOperationException("Selection identity cannot be null.");
    }
}

public sealed class RTGridSelectionController:IDisposable
{
    private readonly RTGridControl grid;
    private readonly RTSelectableGridSource source;
    private bool disposed;

    public RTSelectableGridSource Source=>source;
    public event EventHandler? SelectionChanged;

    private RTGridSelectionController(RTGridControl grid,RTSelectableGridSource source)
    {
        this.grid=grid;this.source=source;
        grid.CellMouseClick+=CellMouseClick;grid.ColumnHeaderMouseClick+=HeaderClick;source.SelectionChanged+=SourceChanged;
    }

    public static RTGridSelectionController Bind(RTGridControl grid,IRTGridSource source,IEnumerable<RTGridColumn> columns,Func<int,object>? identity=null,string caption="✓")
    {
        ArgumentNullException.ThrowIfNull(grid);ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(columns);
        var selectable=new RTSelectableGridSource(source,identity);
        var definitions=new[]{new RTGridColumn(RTSelectableGridSource.SelectionColumnKey,caption,typeof(bool),42){AllowSort=false,Alignment=DataGridViewContentAlignment.MiddleCenter}}
            .Concat(columns).ToArray();
        grid.SetSource(selectable,definitions);
        int index=grid.Columns[RTSelectableGridSource.SelectionColumnKey]!.Index;
        grid.Columns.RemoveAt(index);
        var check=new DataGridViewCheckBoxColumn{
            Name=RTSelectableGridSource.SelectionColumnKey,HeaderText=caption,Width=42,ReadOnly=true,
            SortMode=DataGridViewColumnSortMode.NotSortable,Resizable=DataGridViewTriState.False,
            DefaultCellStyle=new DataGridViewCellStyle{Alignment=DataGridViewContentAlignment.MiddleCenter}
        };
        grid.Columns.Insert(index,check);
        return new RTGridSelectionController(grid,selectable);
    }

    private void CellMouseClick(object? sender,DataGridViewCellMouseEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0||grid.Columns[e.ColumnIndex].Name!=RTSelectableGridSource.SelectionColumnKey)return;
        source.Toggle(e.RowIndex);grid.InvalidateCell(e.ColumnIndex,e.RowIndex);
    }

    private void HeaderClick(object? sender,DataGridViewCellMouseEventArgs e)
    {
        if(e.ColumnIndex<0||grid.Columns[e.ColumnIndex].Name!=RTSelectableGridSource.SelectionColumnKey)return;
        if(source.SelectedCount==source.RowCount)source.ClearSelection();else source.SelectAll();grid.InvalidateColumn(e.ColumnIndex);
    }

    private void SourceChanged(object? sender,EventArgs e){grid.InvalidateColumn(grid.Columns[RTSelectableGridSource.SelectionColumnKey]!.Index);SelectionChanged?.Invoke(this,EventArgs.Empty);}

    public void Dispose()
    {
        if(disposed)return;disposed=true;grid.CellMouseClick-=CellMouseClick;grid.ColumnHeaderMouseClick-=HeaderClick;source.SelectionChanged-=SourceChanged;
    }
}