namespace RT.WinForms.Grid;
/// <summary>Flattened master/detail rows in the same virtual viewport. Detail rows use an explicit column mapping.</summary>
public sealed class RTInlineDetailSource : IRTGridSource
{
    private readonly IRTGridSource master;
    private readonly Func<int,IRTGridSource> factory;
    private readonly Dictionary<int,IRTGridSource> expanded=new();
    private readonly List<(int Master,int Detail)> rows=new();
    private readonly string labelColumn;
    public RTInlineDetailSource(IRTGridSource master,Func<int,IRTGridSource> details,string labelColumn)
    {this.master=master??throw new ArgumentNullException(nameof(master));factory=details??throw new ArgumentNullException(nameof(details));this.labelColumn=labelColumn;Rebuild();}
    public int RowCount=>rows.Count;
    public bool IsDetailRow(int row)=>rows[row].Detail>=0;
    public int MasterRow(int row)=>rows[row].Master;
    public void Toggle(int row){var r=rows[row];if(r.Detail>=0)return;if(!expanded.Remove(r.Master))expanded.Add(r.Master,factory(r.Master)??throw new InvalidOperationException("Detail source cannot be null."));Rebuild();}
    public void CollapseAll(){expanded.Clear();Rebuild();}
    private void Rebuild(){rows.Clear();for(int i=0;i<master.RowCount;i++){rows.Add((i,-1));if(expanded.TryGetValue(i,out var d))for(int j=0;j<d.RowCount;j++)rows.Add((i,j));}}
    public object? GetValue(int row,string column)
    {var r=rows[row];if(r.Detail>=0){var v=expanded[r.Master].GetValue(r.Detail,column);return column==labelColumn?"    "+Convert.ToString(v):v;}var value=master.GetValue(r.Master,column);return column==labelColumn?(expanded.ContainsKey(r.Master)?"▾ ":"▸ ")+Convert.ToString(value):value;}
}