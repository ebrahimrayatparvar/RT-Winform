using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;
public enum RTPivotAggregate { Sum,Count,Average,Min,Max }
public class RTPivotGrid : RTGridControl
{
    private sealed class Cell
    {
        public decimal Sum,Min,Max; public int Count;
        public void Add(decimal v){if(Count==0){Min=Max=v;}else{Min=Math.Min(Min,v);Max=Math.Max(Max,v);}Sum+=v;Count++;}
        public object Value(RTPivotAggregate kind)=>kind switch{RTPivotAggregate.Count=>Count,RTPivotAggregate.Average=>Sum/Count,RTPivotAggregate.Min=>Min,RTPivotAggregate.Max=>Max,_=>Sum};
    }
    private sealed class Source : IRTGridSource
    {
        public string[] Rows=Array.Empty<string>(),Cols=Array.Empty<string>();
        public Dictionary<(string,string),Cell> Cells=new();
        public RTPivotAggregate Aggregate;
        public int RowCount=>Rows.Length;
        public object? GetValue(int row,string column)
        {if(column=="dimension")return Rows[row];int i=int.Parse(column.AsSpan(1),System.Globalization.CultureInfo.InvariantCulture);return Cells.TryGetValue((Rows[row],Cols[i]),out var cell)?cell.Value(Aggregate):null;}
    }
    public void Bind<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,Func<T,decimal> measure,RTPivotAggregate aggregate=RTPivotAggregate.Sum,int maxColumns=256)
    {
        if(maxColumns<1)throw new ArgumentOutOfRangeException(nameof(maxColumns));
        var data=new Source{Aggregate=aggregate};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows){string r=rowKey(item),c=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(c);rowKeys.Add(r);colKeys.Add(c);if(colKeys.Count>maxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");if(!data.Cells.TryGetValue((r,c),out var cell))data.Cells.Add((r,c),cell=new Cell());cell.Add(measure(item));}
        data.Rows=rowKeys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Cols=colKeys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};
        columns.AddRange(data.Cols.Select((c,i)=>new RTGridColumn("c"+i.ToString(System.Globalization.CultureInfo.InvariantCulture),c,aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal))));
        SetSource(data,columns);
    }
}