using System.ComponentModel;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;

public enum RTPivotAggregate { Sum,Count,Average,Min,Max }

public class RTPivotGrid : RTGridControl
{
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
                int ti=int.Parse(column.AsSpan(1),System.Globalization.CultureInfo.InvariantCulture);var aggregate=Aggregates.TryGetValue(Cols[ti],out var mapped)?mapped:Aggregate;
                return aggregate switch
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
            int i=int.Parse(column.AsSpan(1),System.Globalization.CultureInfo.InvariantCulture);var aggregate=Aggregates.TryGetValue(Cols[i],out var mapped)?mapped:Aggregate;
            return Cells.TryGetValue((Rows[row],Cols[i]),out var cell)?cell.Value(aggregate):null;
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
        var data=new Source{Aggregate=aggregate,ShowTotals=ShowGrandTotals};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows)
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
        if(ShowGrandTotals&&RowCount>0)Rows[RowCount-1].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
    }

    public void BindMulti<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,IReadOnlyList<(string Caption,Func<T,decimal> Selector,RTPivotAggregate Aggregate)> values)
    {
        ArgumentNullException.ThrowIfNull(rows);ArgumentNullException.ThrowIfNull(rowKey);ArgumentNullException.ThrowIfNull(columnKey);ArgumentNullException.ThrowIfNull(values);
        if(values.Count==0)throw new ArgumentException("At least one value field is required.",nameof(values));
        if(values.Any(v=>string.IsNullOrWhiteSpace(v.Caption)||v.Selector is null)||values.Select(v=>v.Caption).Distinct(StringComparer.CurrentCulture).Count()!=values.Count)throw new ArgumentException("Value captions must be nonempty and unique.",nameof(values));
        if(MaxColumns<1)throw new ArgumentOutOfRangeException(nameof(MaxColumns));
        var data=new Source{ShowTotals=ShowGrandTotals};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows)
        {
            string r=rowKey(item),baseColumn=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(baseColumn);rowKeys.Add(r);
            foreach(var value in values)
            {
                string column=baseColumn+" · "+value.Caption;colKeys.Add(column);data.Aggregates[column]=value.Aggregate;
                if(colKeys.Count>MaxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");
                if(!data.Cells.TryGetValue((r,column),out var cell))data.Cells.Add((r,column),cell=new Cell());cell.Add(value.Selector(item));
            }
        }
        data.Rows=rowKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();data.Cols=colKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};
        columns.AddRange(data.Cols.Select((column,i)=>new RTGridColumn("c"+i.ToString(System.Globalization.CultureInfo.InvariantCulture),column,data.Aggregates[column]==RTPivotAggregate.Count?typeof(int):typeof(decimal))));
        SetSource(data,columns);
        if(ShowGrandTotals&&RowCount>0)Rows[RowCount-1].DefaultCellStyle.Font=new Font(Font,FontStyle.Bold);
    }

    public void AutoSizePivotColumns(int maximumWidth=280)
    {
        if(maximumWidth<40)throw new ArgumentOutOfRangeException(nameof(maximumWidth));
        AutoResizeColumns(DataGridViewAutoSizeColumnsMode.DisplayedCells);
        foreach(DataGridViewColumn column in Columns)column.Width=Math.Min(column.Width,maximumWidth);
    }
}