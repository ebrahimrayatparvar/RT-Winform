using System.ComponentModel;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;

public enum RTPivotAggregate { Sum,Count,Average,Min,Max }

public sealed class RTPivotDrillDownEventArgs:EventArgs
{
    public string RowKey{get;}
    public string ColumnKey{get;}
    public IReadOnlyList<object> Records{get;}
    public RTPivotDrillDownEventArgs(string rowKey,string columnKey,IReadOnlyList<object> records){RowKey=rowKey;ColumnKey=columnKey;Records=records;}
}

public class RTPivotGrid : RTGridControl
{
    private readonly Dictionary<(string Row,string Col),List<object>> drillIndex=new();
    private string[] drillRows=Array.Empty<string>();
    private readonly Dictionary<string,string> drillColumns=new(StringComparer.Ordinal);
    public event EventHandler<RTPivotDrillDownEventArgs>? DrillDownRequested;

    public RTPivotGrid(){CellDoubleClick+=PivotDoubleClick;}

    private void PivotDoubleClick(object? sender,DataGridViewCellEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<=0||e.RowIndex>=RowCount)return;
        string row=e.RowIndex<drillRows.Length?drillRows[e.RowIndex]:"__total";
        string gridColumn=Columns[e.ColumnIndex].Name;if(!drillColumns.TryGetValue(gridColumn,out var column))return;
        var records=DrillDown(row,column);DrillDownRequested?.Invoke(this,new RTPivotDrillDownEventArgs(row,column,records));
    }

    public IReadOnlyList<object> DrillDown(string rowKey,string columnKey)
    {
        if(rowKey=="__total"&&columnKey=="__total")return drillIndex.Values.SelectMany(x=>x).Distinct(ReferenceEqualityComparer.Instance).ToArray();
        if(rowKey=="__total")return drillIndex.Where(x=>x.Key.Col==columnKey).SelectMany(x=>x.Value).ToArray();
        if(columnKey=="__total")return drillIndex.Where(x=>x.Key.Row==rowKey).SelectMany(x=>x.Value).ToArray();
        return drillIndex.TryGetValue((rowKey,columnKey),out var rows)?rows.ToArray():Array.Empty<object>();
    }

    internal void ConfigureDrillDown<T>(IEnumerable<T> records,Func<T,string> rowKey,Func<T,string> columnKey,IEnumerable<string> displayedRows,IReadOnlyDictionary<string,string> gridColumnMap)
    {
        drillIndex.Clear();drillColumns.Clear();drillRows=displayedRows.ToArray();
        foreach(var pair in gridColumnMap)drillColumns[pair.Key]=pair.Value;
        foreach(var item in records)
        {
            string row=rowKey(item),col=columnKey(item);if(!drillIndex.TryGetValue((row,col),out var list))drillIndex[(row,col)]=list=new List<object>();list.Add(item!);
        }
    }

    private sealed class Cell
    {
        public decimal Sum,Min,Max; public int Count;
        public void Add(decimal v){if(Count==0){Min=Max=v;}else{Min=Math.Min(Min,v);Max=Math.Max(Max,v);}Sum+=v;Count++;}
        public object? Value(RTPivotAggregate kind)=>kind switch{RTPivotAggregate.Count=>Count,RTPivotAggregate.Average=>Count==0?null:Sum/Count,RTPivotAggregate.Min=>Count==0?null:Min,RTPivotAggregate.Max=>Count==0?null:Max,_=>Sum};
    }
    private sealed class Source : IRTGridSource
    {
        public string[] Rows=Array.Empty<string>(),Cols=Array.Empty<string>();
        public Dictionary<(string,string),Cell> Cells=new();
        public RTPivotAggregate Aggregate;
        public Dictionary<string,RTPivotAggregate> Aggregates=new(StringComparer.Ordinal);
        public bool ShowTotals;
        public int RowCount=>Rows.Length+(ShowTotals?1:0);
        public object? GetValue(int row,string column)
        {
            if(ShowTotals&&row==Rows.Length)
            {
                if(column=="dimension")return "Grand Total";
                int ti=int.Parse(column.AsSpan(1),System.Globalization.CultureInfo.InvariantCulture);var totalAggregate=Aggregates.TryGetValue(Cols[ti],out var totalMapped)?totalMapped:Aggregate;
                return totalAggregate switch
                {
                    RTPivotAggregate.Count=>Rows.Sum(r=>Cells.TryGetValue((r,Cols[ti]),out var c)?c.Count:0),
                    RTPivotAggregate.Sum=>Rows.Sum(r=>Cells.TryGetValue((r,Cols[ti]),out var c)?c.Sum:0),
                    RTPivotAggregate.Average=>AverageColumn(ti),
                    RTPivotAggregate.Min=>MinMaxColumn(ti,true),
                    RTPivotAggregate.Max=>MinMaxColumn(ti,false),
                    _=>null
                };
            }
            if(column=="dimension")return Rows[row];
            int i=int.Parse(column.AsSpan(1),System.Globalization.CultureInfo.InvariantCulture);var rowAggregate=Aggregates.TryGetValue(Cols[i],out var rowMapped)?rowMapped:Aggregate;
            return Cells.TryGetValue((Rows[row],Cols[i]),out var cell)?cell.Value(rowAggregate):null;
        }
        private object? AverageColumn(int i){decimal sum=0;int count=0;foreach(var r in Rows)if(Cells.TryGetValue((r,Cols[i]),out var c)){sum+=c.Sum;count+=c.Count;}return count==0?null:sum/count;}
        private object? MinMaxColumn(int i,bool min){decimal? value=null;foreach(var r in Rows)if(Cells.TryGetValue((r,Cols[i]),out var c)&&c.Count>0)value=value is null?(min?c.Min:c.Max):min?Math.Min(value.Value,c.Min):Math.Max(value.Value,c.Max);return value;}
    }

    [DefaultValue(true)]public bool ShowGrandTotals{get;set;}=true;
    [DefaultValue(256)]public int MaxColumns{get;set;}=256;

    public void Bind<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,Func<T,decimal> measure,RTPivotAggregate aggregate=RTPivotAggregate.Sum)
    {
        ArgumentNullException.ThrowIfNull(rows);ArgumentNullException.ThrowIfNull(rowKey);ArgumentNullException.ThrowIfNull(columnKey);ArgumentNullException.ThrowIfNull(measure);
        if(MaxColumns<1)throw new ArgumentOutOfRangeException(nameof(MaxColumns));
        var materialized=rows.ToArray();
        var data=new Source{Aggregate=aggregate,ShowTotals=ShowGrandTotals};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in materialized)
        {
            string r=rowKey(item),c=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(c);rowKeys.Add(r);colKeys.Add(c);
            if(colKeys.Count>MaxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");
            if(!data.Cells.TryGetValue((r,c),out var cell))data.Cells.Add((r,c),cell=new Cell());cell.Add(measure(item));
        }
        data.Rows=rowKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();data.Cols=colKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();
        foreach(var col in data.Cols)data.Aggregates[col]=aggregate;
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};
        columns.AddRange(data.Cols.Select((c,i)=>new RTGridColumn("c"+i.ToString(System.Globalization.CultureInfo.InvariantCulture),c,aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal))));
        SetSource(data,columns);
        ConfigureDrillDown(materialized,rowKey,columnKey,data.Rows,data.Cols.Select((col,i)=>(Key:"c"+i.ToString(System.Globalization.CultureInfo.InvariantCulture),Value:col)).Concat(new[]{(Key:"__none",Value:"__total")}).Where(x=>x.Key!="__none").ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal));
        if(ShowGrandTotals&&RowCount>0)Rows[RowCount-1].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
    }

    public void BindMulti<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,IReadOnlyList<(string Caption,Func<T,decimal> Selector,RTPivotAggregate Aggregate)> values)
    {
        ArgumentNullException.ThrowIfNull(rows);ArgumentNullException.ThrowIfNull(rowKey);ArgumentNullException.ThrowIfNull(columnKey);ArgumentNullException.ThrowIfNull(values);
        if(values.Count==0)throw new ArgumentException("At least one value field is required.",nameof(values));
        if(values.Any(v=>string.IsNullOrWhiteSpace(v.Caption)||v.Selector is null)||values.Select(v=>v.Caption).Distinct(StringComparer.CurrentCulture).Count()!=values.Count)throw new ArgumentException("Value captions must be nonempty and unique.",nameof(values));
        if(MaxColumns<1)throw new ArgumentOutOfRangeException(nameof(MaxColumns));
        var materialized=rows.ToArray();
        var data=new Source{ShowTotals=ShowGrandTotals};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        var baseColumns=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var item in materialized)
        {
            string r=rowKey(item),baseColumn=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(baseColumn);rowKeys.Add(r);
            foreach(var value in values)
            {
                string column=baseColumn+" · "+value.Caption;colKeys.Add(column);baseColumns[column]=baseColumn;data.Aggregates[column]=value.Aggregate;
                if(colKeys.Count>MaxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");
                if(!data.Cells.TryGetValue((r,column),out var cell))data.Cells.Add((r,column),cell=new Cell());cell.Add(value.Selector(item));
            }
        }
        data.Rows=rowKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();data.Cols=colKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};
        columns.AddRange(data.Cols.Select((column,i)=>new RTGridColumn("c"+i.ToString(System.Globalization.CultureInfo.InvariantCulture),column,data.Aggregates[column]==RTPivotAggregate.Count?typeof(int):typeof(decimal))));
        SetSource(data,columns);
        var map=new Dictionary<string,string>(StringComparer.Ordinal);
        for(int i=0;i<data.Cols.Length;i++)map["c"+i.ToString(System.Globalization.CultureInfo.InvariantCulture)]=baseColumns[data.Cols[i]];
        ConfigureDrillDown(materialized,rowKey,columnKey,data.Rows,map);
        if(ShowGrandTotals&&RowCount>0)Rows[RowCount-1].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
    }

    public void AutoSizePivotColumns(int maximumWidth=280)
    {
        if(maximumWidth<40)throw new ArgumentOutOfRangeException(nameof(maximumWidth));
        AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);
        foreach(DataGridViewColumn column in Columns)column.Width=Math.Min(column.Width,maximumWidth);
    }
}