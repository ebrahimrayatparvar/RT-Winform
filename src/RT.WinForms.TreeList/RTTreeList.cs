using RT.WinForms.Grid;
namespace RT.WinForms.TreeList;
public sealed record RTTreeNode(string Key,string? ParentKey,IReadOnlyDictionary<string,object?> Values);
public class RTTreeList : RTGridControl
{
    private sealed class Source : IRTGridSource
    {
        public readonly List<(RTTreeNode Node,int Level)> Rows=new();
        public string TreeColumn="";
        public HashSet<string> Expanded=new(StringComparer.Ordinal);
        public Dictionary<string,List<RTTreeNode>> Children=new(StringComparer.Ordinal);
        public int RowCount=>Rows.Count;
        public object? GetValue(int row,string column)
        {
            var (node,level)=Rows[row];
            node.Values.TryGetValue(column,out var value);
            if(column!=TreeColumn)return value;
            string marker=Children.ContainsKey(node.Key)?Expanded.Contains(node.Key)?"▾ ":"▸ ":"  ";
            return new string(' ',Math.Min(level,100)*3)+marker+Convert.ToString(value);
        }
    }
    private readonly Source data=new();
    private RTTreeNode[] roots=Array.Empty<RTTreeNode>();
    public RTTreeList() { CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&e.RowIndex<data.Rows.Count)Toggle(data.Rows[e.RowIndex].Node.Key);}; }
    public void SetNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn)
    {
        ArgumentNullException.ThrowIfNull(nodes); ArgumentNullException.ThrowIfNull(columns);
        var items=nodes.ToArray(); var specs=columns.ToArray();
        if(!specs.Any(c=>c.Key==treeColumn&&c.ValueType==typeof(string)))throw new ArgumentException("Tree column must be a string column.",nameof(treeColumn));
        var index=items.ToDictionary(n=>n.Key,StringComparer.Ordinal);
        if(items.Any(n=>string.IsNullOrEmpty(n.Key)||n.ParentKey is not null&&!index.ContainsKey(n.ParentKey)))throw new ArgumentException("Invalid tree keys.",nameof(nodes));
        var children=items.Where(n=>n.ParentKey is not null).GroupBy(n=>n.ParentKey!,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.Ordinal);
        var newRoots=items.Where(n=>n.ParentKey is null).ToArray();
        var pending=new Stack<RTTreeNode>(newRoots); int visited=0;
        while(pending.TryPop(out var n)){visited++;if(children.TryGetValue(n.Key,out var descendants))foreach(var child in descendants)pending.Push(child);}
        if(visited!=items.Length)throw new ArgumentException("Cycles are not supported.",nameof(nodes));
        data.Children=children; roots=newRoots; data.TreeColumn=treeColumn;data.Expanded.Clear();Rebuild();SetSource(data,specs);
    }
    public void Toggle(string key)
    { if(!data.Children.ContainsKey(key))return;if(!data.Expanded.Add(key))data.Expanded.Remove(key);Rebuild();RefreshRows(); }
    public void ExpandAll(){data.Expanded.UnionWith(data.Children.Keys);Rebuild();RefreshRows();}
    public void CollapseAll(){data.Expanded.Clear();Rebuild();RefreshRows();}
    private void Rebuild()
    {
        data.Rows.Clear(); var stack=new Stack<(RTTreeNode Node,int Level)>();
        for(int i=roots.Length-1;i>=0;i--)stack.Push((roots[i],0));
        while(stack.TryPop(out var entry)){data.Rows.Add(entry);if(data.Expanded.Contains(entry.Node.Key)&&data.Children.TryGetValue(entry.Node.Key,out var children))for(int i=children.Count-1;i>=0;i--)stack.Push((children[i],entry.Level+1));}
    }
}