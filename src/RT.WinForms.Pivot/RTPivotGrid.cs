using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;
public enum RTPivotAggregate{Sum,Count,Average,Min,Max}
public sealed record RTPivotMeasure<T>(string Key,string Caption,Func<T,decimal> Selector,RTPivotAggregate Aggregate=RTPivotAggregate.Sum);
public sealed class RTPivotDrillDownEventArgs:EventArgs
{
    public string RowKey{get;}public string ColumnKey{get;}public IReadOnlyList<object> Records{get;}
    public RTPivotDrillDownEventArgs(string rowKey,string columnKey,IReadOnlyList<object> records){RowKey=rowKey;ColumnKey=columnKey;Records=records;}
}
[Designer("RTControlDesigner")]
public class RTPivotGrid:RTGridControl
{
    private sealed class Cell{public decimal Sum,Min,Max;public int Count;public void Add(decimal v){if(Count==0){Min=Max=v;}else{Min=Math.Min(Min,v);Max=Math.Max(Max,v);}Sum+=v;Count++;}public object? Value(RTPivotAggregate kind)=>Count==0?null:kind switch{RTPivotAggregate.Count=>Count,RTPivotAggregate.Average=>Sum/Count,RTPivotAggregate.Min=>Min,RTPivotAggregate.Max=>Max,_=>Sum};}
    private sealed class Source:IRTGridSource
    {
        public string[] Rows=Array.Empty<string>(),Cols=Array.Empty<string>();public Dictionary<(string,string),Cell> Cells=new();public RTPivotAggregate Aggregate;public int RowCount=>Rows.Length;
        public object? GetValue(int row,string column){if(column=="dimension")return Rows[row];int i=int.Parse(column.AsSpan(1),CultureInfo.InvariantCulture);return Cells.TryGetValue((Rows[row],Cols[i]),out var cell)?cell.Value(Aggregate):null;}
    }
    private sealed class AdvancedSource:IRTGridSource
    {
        public string[] Rows=Array.Empty<string>(),Cols=Array.Empty<string>(),Measures=Array.Empty<string>();public Dictionary<(string Row,string Col,string Measure),Cell> Cells=new();public Dictionary<string,RTPivotAggregate> Aggregates=new(StringComparer.Ordinal);public int RowCount=>Rows.Length+1;
        public object? GetValue(int row,string column){if(column=="dimension")return row==Rows.Length?"Grand Total":Rows[row];var parts=column.Split('|',2);if(parts.Length!=2)return null;string col=parts[0],measure=parts[1];var aggregate=Aggregates[measure];if(row==Rows.Length)return Merge(Cells.Where(x=>x.Key.Measure==measure&&(col=="__total"||x.Key.Col==col)).Select(x=>x.Value),aggregate);string rowKey=Rows[row];if(col=="__total")return Merge(Cells.Where(x=>x.Key.Row==rowKey&&x.Key.Measure==measure).Select(x=>x.Value),aggregate);return Cells.TryGetValue((rowKey,col,measure),out var cell)?cell.Value(aggregate):null;}
        private static object? Merge(IEnumerable<Cell> cells,RTPivotAggregate aggregate){decimal sum=0,min=0,max=0;int count=0;bool any=false;foreach(var c in cells){if(c.Count==0)continue;if(!any){min=c.Min;max=c.Max;any=true;}else{min=Math.Min(min,c.Min);max=Math.Max(max,c.Max);}sum+=c.Sum;count+=c.Count;}if(!any)return null;return aggregate switch{RTPivotAggregate.Count=>count,RTPivotAggregate.Average=>sum/count,RTPivotAggregate.Min=>min,RTPivotAggregate.Max=>max,_=>sum};}
    }
    private readonly Dictionary<(string Row,string Col),List<object>> drill=new();
    private readonly Dictionary<string,string> columnKeys=new(StringComparer.Ordinal);
    private string[] currentRows=Array.Empty<string>();
    public event EventHandler<RTPivotDrillDownEventArgs>? DrillDownRequested;
    public RTPivotGrid(){CellDoubleClick+=(_,e)=>{if(e.RowIndex<0||e.ColumnIndex<=0)return;string row=e.RowIndex<currentRows.Length?currentRows[e.RowIndex]:"__total";string column=columnKeys.GetValueOrDefault(Columns[e.ColumnIndex].Name,"__total");DrillDownRequested?.Invoke(this,new(row,column,DrillDown(row,column)));};}
    public IReadOnlyList<object> DrillDown(string rowKey,string columnKey)
    {
        if(rowKey=="__total"&&columnKey=="__total")return drill.Values.SelectMany(x=>x).Distinct(ReferenceEqualityComparer.Instance).ToArray();
        if(rowKey=="__total")return drill.Where(x=>x.Key.Col==columnKey).SelectMany(x=>x.Value).ToArray();
        if(columnKey=="__total")return drill.Where(x=>x.Key.Row==rowKey).SelectMany(x=>x.Value).ToArray();
        return drill.TryGetValue((rowKey,columnKey),out var rows)?rows.ToArray():Array.Empty<object>();
    }
    public void Bind<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,Func<T,decimal> measure,RTPivotAggregate aggregate=RTPivotAggregate.Sum,int maxColumns=256)
    {
        if(maxColumns<1)throw new ArgumentOutOfRangeException(nameof(maxColumns));drill.Clear();columnKeys.Clear();var data=new Source{Aggregate=aggregate};var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows){string r=rowKey(item),c=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(c);rowKeys.Add(r);colKeys.Add(c);if(colKeys.Count>maxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");if(!data.Cells.TryGetValue((r,c),out var cell))data.Cells.Add((r,c),cell=new Cell());cell.Add(measure(item));if(!drill.TryGetValue((r,c),out var list))drill.Add((r,c),list=new());list.Add(item!);}
        data.Rows=rowKeys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Cols=colKeys.OrderBy(x=>x,StringComparer.Ordinal).ToArray();currentRows=data.Rows;
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};columns.AddRange(data.Cols.Select((c,i)=>{string key="c"+i.ToString(CultureInfo.InvariantCulture);columnKeys[key]=c;return new RTGridColumn(key,c,aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal));}));SetSource(data,columns);
    }
    public void BindAdvanced<T>(IEnumerable<T> rows,Func<T,string> rowKey,Func<T,string> columnKey,IEnumerable<RTPivotMeasure<T>> measures,bool includeTotals=true,int maxColumns=256)
    {
        ArgumentNullException.ThrowIfNull(rows);ArgumentNullException.ThrowIfNull(rowKey);ArgumentNullException.ThrowIfNull(columnKey);ArgumentNullException.ThrowIfNull(measures);drill.Clear();columnKeys.Clear();
        var ms=measures.ToArray();if(ms.Length==0||ms.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=ms.Length)throw new ArgumentException("Measures must have unique keys.",nameof(measures));
        var data=new AdvancedSource();foreach(var m in ms)data.Aggregates.Add(m.Key,m.Aggregate);var rk=new HashSet<string>(StringComparer.Ordinal);var ck=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in rows){string r=rowKey(item),c=columnKey(item);ArgumentNullException.ThrowIfNull(r);ArgumentNullException.ThrowIfNull(c);rk.Add(r);ck.Add(c);if(ck.Count*ms.Length+(includeTotals?ms.Length:0)>maxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");foreach(var m in ms){var key=(r,c,m.Key);if(!data.Cells.TryGetValue(key,out var cell))data.Cells.Add(key,cell=new Cell());cell.Add(m.Selector(item));}if(!drill.TryGetValue((r,c),out var list))drill.Add((r,c),list=new());list.Add(item!);}
        data.Rows=rk.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Cols=ck.OrderBy(x=>x,StringComparer.Ordinal).ToArray();data.Measures=ms.Select(x=>x.Key).ToArray();currentRows=data.Rows;
        var columns=new List<RTGridColumn>{new("dimension","Dimension",typeof(string),180)};foreach(var c in data.Cols)foreach(var m in ms){string key=c+"|"+m.Key;columnKeys[key]=c;columns.Add(new RTGridColumn(key,c+" · "+m.Caption,m.Aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal),120));}if(includeTotals)foreach(var m in ms){string key="__total|"+m.Key;columnKeys[key]="__total";columns.Add(new RTGridColumn(key,"Total · "+m.Caption,m.Aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal),130));}SetSource(data,columns);
    }
}
