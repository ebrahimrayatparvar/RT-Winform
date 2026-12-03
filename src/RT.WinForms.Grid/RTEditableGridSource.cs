namespace RT.WinForms.Grid;
public interface IRTEditableGridSource:IRTGridSource
{
    bool CanEdit(string column);
    bool TrySetValue(int row,string column,object? value,out string? error);
}
public sealed class RTEditableGridSource<T>:IRTEditableGridSource
{
    private readonly IList<T> rows;
    private readonly IReadOnlyDictionary<string,Func<T,object?>> getters;
    private readonly IReadOnlyDictionary<string,Func<T,object?,T>> setters;
    public RTEditableGridSource(IList<T> rows,IReadOnlyDictionary<string,Func<T,object?>> getters,IReadOnlyDictionary<string,Func<T,object?,T>> setters){this.rows=rows;this.getters=getters;this.setters=setters;}
    public int RowCount=>rows.Count;
    public object? GetValue(int row,string column)=>getters[column](rows[row]);
    public bool CanEdit(string column)=>setters.ContainsKey(column);
    public bool TrySetValue(int row,string column,object? value,out string? error)
    {
        error=null;if(!setters.TryGetValue(column,out var setter)){error="Column is read-only.";return false;}
        try{rows[row]=setter(rows[row],value);return true;}catch(Exception e)when(e is ArgumentException or FormatException or InvalidCastException or OverflowException or InvalidOperationException){error=e.Message;return false;}
    }
}