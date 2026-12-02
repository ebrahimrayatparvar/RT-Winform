namespace RT.WinForms.Grid;
// A flattened, expandable view; data rows retain the original source values.
public sealed class RTGroupedGridSource : IRTGridSource
{
    private sealed record Group(object? Key,int[] Rows);
    private readonly IRTGridSource source;
    private readonly string column;
    private readonly Group[] groups;
    private readonly HashSet<int> collapsed=new();
    private readonly List<(int Group,int Row)> visible=new();
    public RTGroupedGridSource(IRTGridSource source,string column)
    {
        this.source=source;this.column=column;
        groups=Enumerable.Range(0,source.RowCount).GroupBy(i=>source.GetValue(i,column)).Select(g=>new Group(g.Key,g.ToArray())).ToArray();Rebuild();
    }
    public int RowCount=>visible.Count;
    public bool IsGroupRow(int row)=>visible[row].Row<0;
    public object? GetValue(int row,string key){var entry=visible[row];if(entry.Row>=0)return source.GetValue(entry.Row,key);return key==column?$"{(collapsed.Contains(entry.Group)?"▸":"▾")} {groups[entry.Group].Key} ({groups[entry.Group].Rows.Length})":null;}
    public void Toggle(int row){var entry=visible[row];if(entry.Row>=0)return;if(!collapsed.Add(entry.Group))collapsed.Remove(entry.Group);Rebuild();}
    private void Rebuild(){visible.Clear();for(int i=0;i<groups.Length;i++){visible.Add((i,-1));if(!collapsed.Contains(i))foreach(int row in groups[i].Rows)visible.Add((i,row));}}
}