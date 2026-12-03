using System.Globalization;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;
public enum RTPivotAggregate { Sum,Count,Average,Min,Max }
public sealed record RTPivotMeasure<T>(string Key,string Caption,Func<T,decimal> Selector,RTPivotAggregate Aggregate=RTPivotAggregate.Sum);
public class RTPivotGrid : RTGridControl
{
    private sealed class Cell
    {
        public decimal Sum,Min,Max;public int Count;
        public void Add(decimal v){if(Count==0){Min=Max=v;}else{Min=Math.Min(Min,v);Max=Math.Max(Max,v);}Sum+=v;Count++;}
        public object? Value(RTPivotAggregate kind)=>Count==0?null:kind switch{RTPivotAggregate.Count=>Count,RTPivotAggregate.Average=>Sum/Count,RTPivotAggregate.Min=>Min,RTPivotAggregate.Max=>Max,_=>Sum};
    }
    private sealed class Source : IRTGridSource
    {
        public string[] Rows=Array.Empty<string>(),Cols=Array.Empty<string>();
        public Dictionary<(string,string),Cell> Cells=new();
        public RTPivotAggregate Aggregate;
        public int RowCount=>Rows.Length;
        public object? GetValue(int row,string column){if(column=="dimension")return Rows[row];int i=int.Parse(column.AsSpan(1),CultureInfo.InvariantCulture);return Cells.TryGetValue((Rows[row],Cols[i]),out var cell)?cell.Value(Aggregate):null;}
    }
    private sealed class AdvancedSource : IRTGridSource
    {
        public string[] Rows=Array.Empty<string>(),Cols=Array.Empty<string>(),Measures=Array.Empty<string>();
        public Dictionary<(string Row,string Col,string Measure),Cell> Cells=new();
        public Dictionary<string,RTPivotAggregate> Aggregates=new(StringComparer.Ordinal);
        public int RowCount=>Rows.Length+1;
        public object? GetValue(int row,string column)
        {
            if(column=="dimension")return row==Rows.Length?"Grand Total":Rows[row];
            var parts=column.Split('|',2);if(parts.Length!=2)return null;string col=parts[0],measure=parts[1];var aggregate=Aggregates[measure];
            if(row==Rows.Length)
            {
                var all=Cells.Where(x=>x.Key.Measure==measure&&(col=="__total"||x.Key.Col==col)).Select(x=>x.Value).ToArray();
                return Merge(all,aggregate);
            }
            string rowKey=Rows[row];
            if(col=="__total")return Merge(Cells.Where(x=>x.Key.Row==rowKey&&x.Key.Measure==measure).Select(x=>x.Value),aggregate);
            return Cells.TryGetValue((rowKey,col,measure),out var cell)?cell.Value(aggregate):null;
        }
        private static object? Merge(IEnumerable<Cell> cells,RTPivotAggregate aggregate)
        {
            decimal sum=0,min=0,max=0;int count=0;bool any=false;
            foreach(var c in cells){if(c.Count==0)continue;if(!any){min=c.Min;max=c.Max;any=true;}else{min=Math.Min(min,c.Min);max=Math.Max(max,c.Max);}sum+=c.Sum;count+=c.Count;}
            if(!any)return null;return aggregate switch{RTPivotAggregate.Count=>count,RTPivotAggregate.Average=>sum/count,RTPivotAggregate.Min=>min,RTPivotAggregate.Max=>max,_=>sum};
        }
    }
    public void Bind<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,Func<T,decimal> measure,RTPivotAggregate aggregate=RTPivotAggregate.Sum,int maxColumns=256)
    {
        if(maxColumns<1)throw new ArgumentOutOfRangeException(nameof(maxColumns));
        var data=new Source{Aggregate=aggregate};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows){string r=rowKey(item),c=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(c);rowKeys.Add(r);colKeys.Add(c);if(colKeys.Count>maxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");if(!data.Cells.TryGetValue((r,c),out var cell))data.Cells.Add((r,c),cell=new Cell());cell.Add(measure(item));}
        data.Rows=rowKeys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Cols=colKeys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};
        columns.AddRange(data.Cols.Select((c,i)=>new RTGridColumn("c"+i.ToString(CultureInfo.InvariantCulture),c,aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal))));
        SetSource(data,columns);
    }
    public void BindAdvanced<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,IEnumerable<RTPivotMeasure<T>> measures,bool includeTotals=true,int maxColumns=256)
    {
        ArgumentNullException.ThrowIfNull(rows);ArgumentNullException.ThrowIfNull(rowKey);ArgumentNullException.ThrowIfNull(columnKey);ArgumentNullException.ThrowIfNull(measures);
        var ms=measures.ToArray();if(ms.Length==0||ms.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=ms.Length)throw new ArgumentException("Measures must have unique keys.",nameof(measures));
        var data=new AdvancedSource();foreach(var m in ms)data.Aggregates.Add(m.Key,m.Aggregate);
        var rk=new HashSet<string>(StringComparer.Ordinal);var ck=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows)
        {
            string r=rowKey(item),c=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(c);rk.Add(r);ck.Add(c);
            if(ck.Count*ms.Length+(includeTotals?ms.Length:0)>maxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");
            foreach(var m in ms){var key=(r,c,m.Key);if(!data.Cells.TryGetValue(key,out var cell))data.Cells.Add(key,cell=new Cell());cell.Add(m.Selector(item));}
        }
        data.Rows=rk.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Cols=ck.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Measures=ms.Select(x=>x.Key).ToArray();
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};
        foreach(var c in data.Cols)foreach(var m in ms)columns.Add(new RTGridColumn(c+"|"+m.Key,c+" · "+m.Caption,m.Aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal),120));
        if(includeTotals)foreach(var m in ms)columns.Add(new RTGridColumn("__total|"+m.Key,"Total · "+m.Caption,m.Aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal),130));
        SetSource(data,columns);
    }
}