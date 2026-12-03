namespace RT.WinForms.Grid;
public enum RTSummaryKind { Count,Sum,Average,Minimum,Maximum }
public interface IRTKeyedGridSource:IRTGridSource
{
    object GetRowKey(int row);
    int IndexOfKey(object key);
}
public sealed class RTMemoryGridSource<T>:IRTKeyedGridSource
{
    private readonly IReadOnlyList<T> rows;
    private readonly IReadOnlyDictionary<string,Func<T,object?>> selectors;
    private readonly Func<T,object>? keySelector;
    private readonly Dictionary<object,int> sourceIndexByKey=new();
    private int[] view;
    public RTMemoryGridSource(IReadOnlyList<T> rows,IReadOnlyDictionary<string,Func<T,object?>> selectors,Func<T,object>? keySelector=null)
    {
        this.rows=rows??throw new ArgumentNullException(nameof(rows));this.selectors=selectors??throw new ArgumentNullException(nameof(selectors));this.keySelector=keySelector;
        if(keySelector is null){for(int i=0;i<rows.Count;i++)sourceIndexByKey.Add(i,i);}
        else for(int i=0;i<rows.Count;i++){var key=keySelector(rows[i])??throw new ArgumentException("Row keys cannot be null.",nameof(keySelector));if(!sourceIndexByKey.TryAdd(key,i))throw new ArgumentException("Row keys must be unique.",nameof(keySelector));}
        view=Enumerable.Range(0,rows.Count).ToArray();
    }
    public int RowCount=>view.Length;
    public T GetRow(int row)=>rows[view[row]];
    public object? GetValue(int row,string column)=>selectors[column](GetRow(row));
    public object GetRowKey(int row)=>keySelector is null?view[row]:keySelector(GetRow(row));
    public int IndexOfKey(object key){if(!sourceIndexByKey.TryGetValue(key,out var sourceIndex))return -1;return Array.IndexOf(view,sourceIndex);}
    public bool TryGetRowByKey(object key,out T? row){if(sourceIndexByKey.TryGetValue(key,out var index)){row=rows[index];return true;}row=default;return false;}
    public void ApplyQuery(Func<T,bool>? filter=null,Comparison<T>? comparison=null)
    {
        var result=Enumerable.Range(0,rows.Count).Where(i=>filter is null||filter(rows[i])).ToArray();
        if(comparison is not null)Array.Sort(result,(a,b)=>{int c=comparison(rows[a],rows[b]);return c==0?a.CompareTo(b):c;});
        view=result;
    }
    public object? Summarize(string column,RTSummaryKind kind)
    {
        if(kind==RTSummaryKind.Count)return RowCount;
        var select=selectors[column];decimal sum=0;int count=0;object? extreme=null;
        foreach(int i in view){var v=select(rows[i]);if(v is null||v==DBNull.Value)continue;if(kind is RTSummaryKind.Sum or RTSummaryKind.Average){sum+=Convert.ToDecimal(v,System.Globalization.CultureInfo.InvariantCulture);count++;}else if(extreme is null||(kind==RTSummaryKind.Minimum?Comparer<object>.Default.Compare(v,extreme)<0:Comparer<object>.Default.Compare(v,extreme)>0))extreme=v;}
        return kind switch{RTSummaryKind.Sum=>sum,RTSummaryKind.Average=>count==0?null:sum/count,_=>extreme};
    }
    public IReadOnlyList<(object? Key,int Count)> GroupCounts(string column)=>view.GroupBy(i=>selectors[column](rows[i])).Select(g=>(g.Key,g.Count())).ToArray();
}
