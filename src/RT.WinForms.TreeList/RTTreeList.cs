using System.ComponentModel;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.TreeList;

public sealed record RTTreeNode(string Key,string? ParentKey,IReadOnlyDictionary<string,object?> Values);
public sealed record RTTreeSummary(string Column, RTSummaryKind Kind);

public class RTTreeList : RTGridControl
{
    private sealed class Source : IRTGridSource
    {
        public readonly List<(RTTreeNode Node,int Level)> Rows=new();
        public string TreeColumn="";
        public HashSet<string> Expanded=new(StringComparer.Ordinal);
        public Dictionary<string,List<RTTreeNode>> Children=new(StringComparer.Ordinal);
        public Dictionary<string,RTTreeNode> Index=new(StringComparer.Ordinal);
        public int RowCount=>Rows.Count;
        public object? GetValue(int row,string column)
        {
            var (node,level)=Rows[row];
            node.Values.TryGetValue(column,out var value);
            if(column==TreeColumn)
            {
                string marker=Children.ContainsKey(node.Key)?Expanded.Contains(node.Key)?"▾ ":"▸ ":"  ";
                return new string(' ',Math.Min(level,100)*3)+marker+Convert.ToString(value);
            }
            return value;
        }
    }

    private readonly Source data=new();
    private RTTreeNode[] roots=Array.Empty<RTTreeNode>();
    private string? filterText;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int VisibleNodeCount=>data.Rows.Count;

    public event EventHandler? StructureChanged;

    public RTTreeList()
    {
        CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&e.RowIndex<data.Rows.Count)Toggle(data.Rows[e.RowIndex].Node.Key);};
        KeyDown+=(_,e)=>{if(CurrentCell is null)return;var key=data.Rows[CurrentCell.RowIndex].Node.Key;if(e.KeyCode==Keys.Right){Expand(key);e.Handled=true;}else if(e.KeyCode==Keys.Left){Collapse(key);e.Handled=true;}};
        CellFormatting+=(_,e)=>{if(e.RowIndex<0||e.ColumnIndex<0)return;if(e.RowIndex%2==1)e.CellStyle.BackColor=RTRenderer.Blend(RTThemeManager.Current.Surface,RTThemeManager.Current.Border,.18);};
    }

    public void SetNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,IEnumerable<RTTreeSummary>? summaries=null)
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
        data.Children=children;data.Index=index;roots=newRoots;data.TreeColumn=treeColumn;data.Expanded.Clear();filterText=null;
        Rebuild();SetSource(data,specs);StructureChanged?.Invoke(this,EventArgs.Empty);
    }

    public void SetFilter(string? text){filterText=string.IsNullOrWhiteSpace(text)?null:text.Trim();Rebuild();RefreshRows();}
    public void Toggle(string key){if(!data.Children.ContainsKey(key))return;if(!data.Expanded.Add(key))data.Expanded.Remove(key);Rebuild();RefreshRows();StructureChanged?.Invoke(this,EventArgs.Empty);}
    public void Expand(string key){if(data.Children.ContainsKey(key)&&data.Expanded.Add(key)){Rebuild();RefreshRows();StructureChanged?.Invoke(this,EventArgs.Empty);}}
    public void Collapse(string key){if(data.Expanded.Remove(key)){Rebuild();RefreshRows();StructureChanged?.Invoke(this,EventArgs.Empty);}}
    public void ExpandAll(){data.Expanded.UnionWith(data.Children.Keys);Rebuild();RefreshRows();StructureChanged?.Invoke(this,EventArgs.Empty);}
    public void CollapseAll(){data.Expanded.Clear();Rebuild();RefreshRows();StructureChanged?.Invoke(this,EventArgs.Empty);}
    public IReadOnlyList<RTTreeNode> SelectedNodes()=>SelectedRows.Cast<DataGridViewRow>().Where(r=>r.Index>=0&&r.Index<data.Rows.Count).Select(r=>data.Rows[r.Index].Node).ToArray();

    public object? Summarize(string key,string column,RTSummaryKind kind)
    {
        if(!data.Index.TryGetValue(key,out var node))throw new ArgumentException("Unknown node.",nameof(key));
        var rows=DescendantsAndSelf(node).Select(n=>n.Values.TryGetValue(column,out var v)?v:null).Where(v=>v is not null&&v!=DBNull.Value).ToArray();
        if(kind==RTSummaryKind.Count)return rows.Length;
        var decimals=rows.Select(v=>Convert.ToDecimal(v,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        return kind switch{RTSummaryKind.Sum=>decimals.Sum(),RTSummaryKind.Average=>decimals.Length==0?null:decimals.Average(),RTSummaryKind.Minimum=>decimals.Length==0?null:decimals.Min(),RTSummaryKind.Maximum=>decimals.Length==0?null:decimals.Max(),_=>null};
    }

    private IEnumerable<RTTreeNode> DescendantsAndSelf(RTTreeNode node)
    {
        var stack=new Stack<RTTreeNode>();stack.Push(node);
        while(stack.TryPop(out var current)){yield return current;if(data.Children.TryGetValue(current.Key,out var children))for(int i=children.Count-1;i>=0;i--)stack.Push(children[i]);}
    }

    private bool Matches(RTTreeNode node)
    {
        if(filterText is null)return true;
        if(node.Values.Values.Any(v=>(Convert.ToString(v)??"").Contains(filterText,StringComparison.CurrentCultureIgnoreCase)))return true;
        return data.Children.TryGetValue(node.Key,out var children)&&children.Any(Matches);
    }

    private void Rebuild()
    {
        data.Rows.Clear(); var stack=new Stack<(RTTreeNode Node,int Level)>();
        for(int i=roots.Length-1;i>=0;i--)if(Matches(roots[i]))stack.Push((roots[i],0));
        while(stack.TryPop(out var entry))
        {
            data.Rows.Add(entry);
            bool expand=data.Expanded.Contains(entry.Node.Key)||filterText is not null;
            if(expand&&data.Children.TryGetValue(entry.Node.Key,out var children))for(int i=children.Count-1;i>=0;i--)if(Matches(children[i]))stack.Push((children[i],entry.Level+1));
        }
    }
}