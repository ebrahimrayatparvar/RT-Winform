using System.ComponentModel;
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
        public HashSet<string>? VisibleKeys;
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
    private readonly Dictionary<string,RTTreeNode> index=new(StringComparer.Ordinal);
    private Func<RTTreeNode,bool>? filter;
    public RTTreeList()
    {
        CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&e.RowIndex<data.Rows.Count)Toggle(data.Rows[e.RowIndex].Node.Key);};
        KeyDown+=(_,e)=>{if(CurrentCell is null||CurrentCell.RowIndex<0||CurrentCell.RowIndex>=data.Rows.Count)return;var key=data.Rows[CurrentCell.RowIndex].Node.Key;if(e.KeyCode==Keys.Right){Expand(key);e.Handled=true;}else if(e.KeyCode==Keys.Left){Collapse(key);e.Handled=true;}};
    }
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedKey=>CurrentCell is null||CurrentCell.RowIndex<0||CurrentCell.RowIndex>=data.Rows.Count?null:data.Rows[CurrentCell.RowIndex].Node.Key;
    public void SetNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn)
    {
        ArgumentNullException.ThrowIfNull(nodes);ArgumentNullException.ThrowIfNull(columns);
        var items=nodes.ToArray();var specs=columns.ToArray();
        if(!specs.Any(c=>c.Key==treeColumn&&c.ValueType==typeof(string)))throw new ArgumentException("Tree column must be a string column.",nameof(treeColumn));
        if(items.Select(n=>n.Key).Distinct(StringComparer.Ordinal).Count()!=items.Length)throw new ArgumentException("Tree keys must be unique.",nameof(nodes));
        var lookup=items.ToDictionary(n=>n.Key,StringComparer.Ordinal);
        if(items.Any(n=>string.IsNullOrEmpty(n.Key)||n.ParentKey is not null&&!lookup.ContainsKey(n.ParentKey)))throw new ArgumentException("Invalid tree keys.",nameof(nodes));
        var children=items.Where(n=>n.ParentKey is not null).GroupBy(n=>n.ParentKey!,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.Ordinal);
        var newRoots=items.Where(n=>n.ParentKey is null).ToArray();
        var pending=new Stack<RTTreeNode>(newRoots);int visited=0;
        while(pending.TryPop(out var n)){visited++;if(children.TryGetValue(n.Key,out var descendants))foreach(var child in descendants)pending.Push(child);}
        if(visited!=items.Length)throw new ArgumentException("Cycles are not supported.",nameof(nodes));
        index.Clear();foreach(var item in items)index.Add(item.Key,item);
        data.Children=children;roots=newRoots;data.TreeColumn=treeColumn;data.Expanded.Clear();filter=null;Rebuild();SetSource(data,specs);
    }
    public void Toggle(string key){if(!data.Children.ContainsKey(key))return;if(!data.Expanded.Add(key))data.Expanded.Remove(key);Rebuild();RefreshRows();}
    public void Expand(string key){if(data.Children.ContainsKey(key)&&data.Expanded.Add(key)){Rebuild();RefreshRows();}}
    public void Collapse(string key){if(data.Expanded.Remove(key)){Rebuild();RefreshRows();}}
    public void ExpandAll(){data.Expanded.UnionWith(data.Children.Keys);Rebuild();RefreshRows();}
    public void CollapseAll(){data.Expanded.Clear();Rebuild();RefreshRows();}
    public bool ExpandTo(string key)
    {
        if(!index.TryGetValue(key,out var node))return false;
        while(node.ParentKey is not null&&index.TryGetValue(node.ParentKey,out var parent)){data.Expanded.Add(parent.Key);node=parent;}
        Rebuild();RefreshRows();return SelectNode(key);
    }
    public bool SelectNode(string key)
    {
        int row=data.Rows.FindIndex(x=>x.Node.Key==key);if(row<0)return false;CurrentCell=Columns.Count==0?null:Rows[row].Cells[0];if(CurrentCell is not null)FirstDisplayedScrollingRowIndex=Math.Max(0,row);return true;
    }
    public void SetFilter(Func<RTTreeNode,bool>? predicate)
    {
        filter=predicate;
        if(filter is null)data.VisibleKeys=null;
        else
        {
            var visible=new HashSet<string>(StringComparer.Ordinal);
            foreach(var node in index.Values.Where(filter))
            {
                var current=node;visible.Add(current.Key);
                while(current.ParentKey is not null&&index.TryGetValue(current.ParentKey,out var parent)){visible.Add(parent.Key);data.Expanded.Add(parent.Key);current=parent;}
            }
            data.VisibleKeys=visible;
        }
        Rebuild();RefreshRows();
    }
    public IReadOnlyList<RTTreeNode> VisibleNodes()=>data.Rows.Select(x=>x.Node).ToArray();
    private void Rebuild()
    {
        data.Rows.Clear();var stack=new Stack<(RTTreeNode Node,int Level)>();
        for(int i=roots.Length-1;i>=0;i--)stack.Push((roots[i],0));
        while(stack.TryPop(out var entry))
        {
            if(data.VisibleKeys is not null&&!data.VisibleKeys.Contains(entry.Node.Key))continue;
            data.Rows.Add(entry);
            if(data.Expanded.Contains(entry.Node.Key)&&data.Children.TryGetValue(entry.Node.Key,out var children))
                for(int i=children.Count-1;i>=0;i--)stack.Push((children[i],entry.Level+1));
        }
    }
}