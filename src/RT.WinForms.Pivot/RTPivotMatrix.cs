using System.Globalization;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;

public sealed record RTPivotDimension<T>(string Key,string Caption,Func<T,object?> Selector);
public sealed record RTPivotValue<T>(string Key,string Caption,Func<T,decimal> Selector,RTPivotAggregate Aggregate=RTPivotAggregate.Sum);
public sealed record RTPivotCalculatedValue(string Key,string Caption,Func<IReadOnlyDictionary<string,decimal?>,decimal?> Calculate);

public static class RTPivotMatrix
{
    private sealed class Aggregate
    {
        public decimal Sum,Min,Max;public int Count;
        public void Add(decimal v){if(Count==0){Min=Max=v;}else{Min=Math.Min(Min,v);Max=Math.Max(Max,v);}Sum+=v;Count++;}
        public decimal? Get(RTPivotAggregate kind)=>Count==0?null:kind switch{RTPivotAggregate.Count=>Count,RTPivotAggregate.Average=>Sum/Count,RTPivotAggregate.Min=>Min,RTPivotAggregate.Max=>Max,_=>Sum};
        public void Merge(Aggregate other){if(other.Count==0)return;if(Count==0){Min=other.Min;Max=other.Max;}else{Min=Math.Min(Min,other.Min);Max=Math.Max(Max,other.Max);}Sum+=other.Sum;Count+=other.Count;}
    }
    private sealed class Source:IRTGridSource
    {
        public required string[] RowKeys;
        public required string[] ColumnKeys;
        public required string[] RowCaptions;
        public required RTPivotValueInfo[] Values;
        public required RTPivotCalculatedValue[] Calculated;
        public required Dictionary<(string Row,string Col,string Value),Aggregate> Cells;
        public bool IncludeTotals;
        public int RowCount=>RowKeys.Length+(IncludeTotals?1:0);
        public object? GetValue(int row,string column)
        {
            bool grand=IncludeTotals&&row==RowKeys.Length;
            if(column=="dimension")return grand?"Grand Total":RowCaptions[row];
            var parts=column.Split('|',2);if(parts.Length!=2)return null;string col=parts[0],valueKey=parts[1];string rowKey=grand?"__total":RowKeys[row];
            var baseValues=BuildBaseValues(rowKey,col);
            var baseValue=Values.FirstOrDefault(x=>x.Key==valueKey);
            if(baseValue is not null)return baseValues.GetValueOrDefault(valueKey);
            var calc=Calculated.FirstOrDefault(x=>x.Key==valueKey);return calc?.Calculate(baseValues);
        }
        private Dictionary<string,decimal?> BuildBaseValues(string row,string col)
        {
            var result=new Dictionary<string,decimal?>(StringComparer.Ordinal);
            foreach(var value in Values)
            {
                Aggregate merged=new();
                foreach(var pair in Cells)
                {
                    if(pair.Key.Value!=value.Key)continue;
                    if(row!="__total"&&pair.Key.Row!=row)continue;
                    if(col!="__total"&&pair.Key.Col!=col)continue;
                    merged.Merge(pair.Value);
                }
                result[value.Key]=merged.Get(value.Aggregate);
            }
            return result;
        }
    }
    private sealed record RTPivotValueInfo(string Key,string Caption,RTPivotAggregate Aggregate);

    public static void Bind<T>(
        RTPivotGrid grid,
        IEnumerable<T> rows,
        IEnumerable<RTPivotDimension<T>> rowDimensions,
        IEnumerable<RTPivotDimension<T>> columnDimensions,
        IEnumerable<RTPivotValue<T>> values,
        IEnumerable<RTPivotCalculatedValue>? calculated=null,
        bool includeTotals=true,
        int maxColumns=512)
    {
        ArgumentNullException.ThrowIfNull(grid);ArgumentNullException.ThrowIfNull(rows);ArgumentNullException.ThrowIfNull(rowDimensions);ArgumentNullException.ThrowIfNull(columnDimensions);ArgumentNullException.ThrowIfNull(values);
        var materialized=rows.ToArray();var rd=rowDimensions.ToArray();var cd=columnDimensions.ToArray();var vs=values.ToArray();var calc=calculated?.ToArray()??Array.Empty<RTPivotCalculatedValue>();
        if(rd.Length==0||cd.Length==0||vs.Length==0)throw new ArgumentException("At least one row dimension, column dimension and value are required.");
        var allKeys=vs.Select(x=>x.Key).Concat(calc.Select(x=>x.Key)).ToArray();
        if(allKeys.Any(string.IsNullOrWhiteSpace)||allKeys.Distinct(StringComparer.Ordinal).Count()!=allKeys.Length)throw new ArgumentException("Value and calculated keys must be unique.");
        string Display(object? v)=>v switch{DateTime d=>RTCalendar.Format(d),DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),null=>"(empty)",IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??"",_=>Convert.ToString(v,CultureInfo.CurrentCulture)??""};
        string Composite(T item,RTPivotDimension<T>[] dims)=>string.Join("",dims.Select(d=>Display(d.Selector(item))));
        string Caption(string key)=>key.Replace(""," / ");
        var cells=new Dictionary<(string Row,string Col,string Value),Aggregate>();
        var rowKeys=new HashSet<string>(StringComparer.Ordinal);var colKeys=new HashSet<string>(StringComparer.Ordinal);
        foreach(var item in materialized)
        {
            string rk=Composite(item,rd),ck=Composite(item,cd);rowKeys.Add(rk);colKeys.Add(ck);
            if((long)colKeys.Count*(vs.Length+calc.Length)+(includeTotals?vs.Length+calc.Length:0)>maxColumns)throw new InvalidOperationException("Pivot column limit exceeded.");
            foreach(var v in vs){var key=(rk,ck,v.Key);if(!cells.TryGetValue(key,out var agg))cells.Add(key,agg=new());agg.Add(v.Selector(item));}
        }
        var sortedRows=rowKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();var sortedCols=colKeys.OrderBy(x=>x,StringComparer.CurrentCulture).ToArray();
        var source=new Source{RowKeys=sortedRows,RowCaptions=sortedRows.Select(Caption).ToArray(),ColumnKeys=sortedCols,Values=vs.Select(x=>new RTPivotValueInfo(x.Key,x.Caption,x.Aggregate)).ToArray(),Calculated=calc,Cells=cells,IncludeTotals=includeTotals};
        var columns=new List<RTGridColumn>{new("dimension",string.Join(" / ",rd.Select(x=>x.Caption)),typeof(string),200){Frozen=true}};
        foreach(var ck in sortedCols)
        {
            foreach(var v in vs)columns.Add(new RTGridColumn(ck+"|"+v.Key,Caption(ck)+" · "+v.Caption,v.Aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal),125){Alignment=DataGridViewContentAlignment.MiddleRight});
            foreach(var c in calc)columns.Add(new RTGridColumn(ck+"|"+c.Key,Caption(ck)+" · "+c.Caption,typeof(decimal),125){Alignment=DataGridViewContentAlignment.MiddleRight});
        }
        if(includeTotals)
        {
            foreach(var v in vs)columns.Add(new RTGridColumn("__total|"+v.Key,"Total · "+v.Caption,v.Aggregate==RTPivotAggregate.Count?typeof(int):typeof(decimal),135){Alignment=DataGridViewContentAlignment.MiddleRight});
            foreach(var c in calc)columns.Add(new RTGridColumn("__total|"+c.Key,"Total · "+c.Caption,typeof(decimal),135){Alignment=DataGridViewContentAlignment.MiddleRight});
        }
        grid.SetSource(source,columns);
        var drillMap=new Dictionary<string,string>(StringComparer.Ordinal);
        foreach(var ck in sortedCols)
        {
            foreach(var v in vs)drillMap[ck+"|"+v.Key]=ck;
            foreach(var calculatedValue in calc)drillMap[ck+"|"+calculatedValue.Key]=ck;
        }
        if(includeTotals)
        {
            foreach(var v in vs)drillMap["__total|"+v.Key]="__total";
            foreach(var calculatedValue in calc)drillMap["__total|"+calculatedValue.Key]="__total";
        }
        grid.ConfigureDrillDown(materialized,item=>Composite(item,rd),item=>Composite(item,cd),sortedRows,drillMap);
    }
}
