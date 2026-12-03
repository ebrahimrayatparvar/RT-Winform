using System.ComponentModel;
using RT.WinForms.Grid;
namespace RT.WinForms.TreeList;
public sealed record RTTreeNode(string Key,string? ParentKey,IReadOnlyDictionary<string,object?> Values);
public sealed class RTTreeNodeEventArgs:EventArgs
{
    public RTTreeNode Node{get;}public RTTreeNodeEventArgs(RTTreeNode node)=>Node=node;
}
public sealed class RTTreeNodeEditedEventArgs:EventArgs
{
    public RTTreeNode OldNode{get;}public RTTreeNode NewNode{get;}
    public RTTreeNodeEditedEventArgs(RTTreeNode oldNode,RTTreeNode newNode){OldNode=oldNode;NewNode=newNode;}
}
[Designer("RTControlDesigner")]
public class RTTreeList:RTGridControl
{
    private sealed class Source:IRTGridSource
    {
        public readonly List<(RTTreeNode Node,int Level)> Rows=new();
        public string TreeColumn="";
        public HashSet<string> Expanded=new(StringComparer.Ordinal);
        public Dictionary<string,List<RTTreeNode>> Children=new(StringComparer.Ordinal);
        public HashSet<string>? VisibleKeys;
        public Dictionary<string,CheckState> Checks=new(StringComparer.Ordinal);
        public HashSet<string> LazyCandidates=new(StringComparer.Ordinal);
        public bool ShowChecks;
        public int RowCount=>Rows.Count;
        public object? GetValue(int row,string column)
        {
            var (node,level)=Rows[row];node.Values.TryGetValue(column,out var value);if(column!=TreeColumn)return value;
            bool hasChildren=Children.ContainsKey(node.Key)||LazyCandidates.Contains(node.Key);
            string marker=hasChildren?Expanded.Contains(node.Key)?"▾ ":"▸ ":"  ";
            string check=ShowChecks?(Checks.GetValueOrDefault(node.Key) switch{CheckState.Checked=>"☑ ",CheckState.Indeterminate=>"◩ ",_=>"☐ "}):"";
            return marker+check+Convert.ToString(value);
        }
    }
    private readonly Source data=new();
    private RTTreeNode[] roots=Array.Empty<RTTreeNode>();
    private readonly Dictionary<string,RTTreeNode> index=new(StringComparer.Ordinal);
    private Func<RTTreeNode,bool>? filter;
    private Func<RTTreeNode,IEnumerable<RTTreeNode>>? lazyLoader;
    private Func<RTTreeNode,CancellationToken,Task<IEnumerable<RTTreeNode>>>? asyncLazyLoader;
    private readonly Dictionary<string,CancellationTokenSource> lazyRequests=new(StringComparer.Ordinal);
    private bool allowNodeEditing;
    [DefaultValue(false)]public bool ShowCheckBoxes{get=>data.ShowChecks;set{data.ShowChecks=value;Invalidate();}}
    [DefaultValue(false)]public bool AllowNodeEditing
    {
        get=>allowNodeEditing;
        set{allowNodeEditing=value;ReadOnly=!value;if(Columns.Count>0)foreach(DataGridViewColumn c in Columns)c.ReadOnly=!value||c.Name!=data.TreeColumn;}
    }
    [DefaultValue(18)]public int IndentWidth{get;set;}=18;
    [DefaultValue(18)]public int NodeImageSize{get;set;}=18;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<RTTreeNode,Image?>? NodeImageSelector{get;set;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<string> CheckedKeys=>data.Checks.Where(x=>x.Value==CheckState.Checked).Select(x=>x.Key).ToArray();
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? SelectedKey=>CurrentCell is null||CurrentCell.RowIndex<0||CurrentCell.RowIndex>=data.Rows.Count?null:data.Rows[CurrentCell.RowIndex].Node.Key;
    public RTTreeList()
    {
        CellFormatting+=FormatTreeCell;CellPainting+=PaintTreeIcon;CellValuePushed+=PushTreeValue;CellBeginEdit+=BeginTreeEdit;
        CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&e.RowIndex<data.Rows.Count)Toggle(data.Rows[e.RowIndex].Node.Key);};
        KeyDown+=(_,e)=>{if(CurrentCell is null||CurrentCell.RowIndex<0||CurrentCell.RowIndex>=data.Rows.Count)return;var key=data.Rows[CurrentCell.RowIndex].Node.Key;if(e.KeyCode==Keys.Right){Expand(key);e.Handled=true;}else if(e.KeyCode==Keys.Left){Collapse(key);e.Handled=true;}else if(e.KeyCode==Keys.Space&&ShowCheckBoxes){SetChecked(key,data.Checks.GetValueOrDefault(key)!=CheckState.Checked,true);e.Handled=true;}};
    }
    public void SetNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn)
    {
        ArgumentNullException.ThrowIfNull(nodes);ArgumentNullException.ThrowIfNull(columns);var items=nodes.ToArray();var specs=columns.ToArray();
        ValidateColumns(specs,treeColumn);LoadIndex(items);lazyLoader=null;asyncLazyLoader=null;CancelLazyRequests();data.LazyCandidates.Clear();data.TreeColumn=treeColumn;data.Expanded.Clear();filter=null;RebuildHierarchy();Rebuild();SetSource(data,specs);ApplyEditability();
    }
    public void SetLazyNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,Func<RTTreeNode,bool> mayHaveChildren,Func<RTTreeNode,IEnumerable<RTTreeNode>> loader)
    {
        ArgumentNullException.ThrowIfNull(mayHaveChildren);ArgumentNullException.ThrowIfNull(loader);SetNodes(nodes,columns,treeColumn);lazyLoader=loader;asyncLazyLoader=null;data.LazyCandidates.UnionWith(index.Values.Where(mayHaveChildren).Select(x=>x.Key));Rebuild();RefreshRows();
    }
    public void SetLazyNodesAsync(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,Func<RTTreeNode,bool> mayHaveChildren,Func<RTTreeNode,CancellationToken,Task<IEnumerable<RTTreeNode>>> loader)
    {
        ArgumentNullException.ThrowIfNull(mayHaveChildren);ArgumentNullException.ThrowIfNull(loader);SetNodes(nodes,columns,treeColumn);lazyLoader=null;asyncLazyLoader=loader;data.LazyCandidates.UnionWith(index.Values.Where(mayHaveChildren).Select(x=>x.Key));Rebuild();RefreshRows();
    }
    private static void ValidateColumns(RTGridColumn[] specs,string treeColumn){if(!specs.Any(c=>c.Key==treeColumn&&c.ValueType==typeof(string)))throw new ArgumentException("Tree column must be a string column.",nameof(treeColumn));}
    private void LoadIndex(IEnumerable<RTTreeNode> items)
    {
        index.Clear();foreach(var n in items){if(string.IsNullOrEmpty(n.Key)||!index.TryAdd(n.Key,n))throw new ArgumentException("Tree keys must be nonempty and unique.");}
        if(index.Values.Any(n=>n.ParentKey is not null&&!index.ContainsKey(n.ParentKey)))throw new ArgumentException("Parent key not found.");
        ValidateAcyclic();
    }
    private void ValidateAcyclic()
    {
        foreach(var n in index.Values){var seen=new HashSet<string>(StringComparer.Ordinal);var current=n;while(current.ParentKey is not null){if(!seen.Add(current.Key))throw new ArgumentException("Cycles are not supported.");current=index[current.ParentKey];}}
    }
    private void RebuildHierarchy(){data.Children=index.Values.Where(n=>n.ParentKey is not null).GroupBy(n=>n.ParentKey!,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.Ordinal);roots=index.Values.Where(n=>n.ParentKey is null).ToArray();}
    public void Toggle(string key){if(data.Expanded.Contains(key))Collapse(key);else Expand(key);}
    public void Expand(string key)=>_ = ExpandAsync(key);
    public async Task ExpandAsync(string key)
    {
        if(!index.TryGetValue(key,out var node))return;
        if(data.LazyCandidates.Contains(key)&&asyncLazyLoader is not null)
        {
            if(lazyRequests.ContainsKey(key))return;NodeLoading?.Invoke(this,new(node));
            var cts=new CancellationTokenSource();lazyRequests[key]=cts;
            try
            {
                var loaded=(await asyncLazyLoader(node,cts.Token)).ToArray();if(cts.IsCancellationRequested||IsDisposed)return;
                data.LazyCandidates.Remove(key);AddLazyChildren(key,loaded);RebuildHierarchy();NodeLoaded?.Invoke(this,new(node));
            }
            catch(OperationCanceledException)when(cts.IsCancellationRequested){return;}
            finally{lazyRequests.Remove(key);cts.Dispose();}
        }
        else if(data.LazyCandidates.Remove(key)&&lazyLoader is not null)
        {
            NodeLoading?.Invoke(this,new(node));var children=lazyLoader(node).ToArray();AddLazyChildren(key,children);RebuildHierarchy();NodeLoaded?.Invoke(this,new(node));
        }
        if((data.Children.ContainsKey(key)||data.LazyCandidates.Contains(key))&&data.Expanded.Add(key)){Rebuild();RefreshRows();}
    }
    private void AddLazyChildren(string key,IEnumerable<RTTreeNode> children)
    {
        foreach(var child in children)
        {
            if(child.ParentKey!=key)throw new InvalidOperationException("Lazy child ParentKey must match the expanded node.");
            if(!index.TryAdd(child.Key,child))throw new InvalidOperationException("Lazy loader returned a duplicate key.");
            data.Checks.TryAdd(child.Key,CheckState.Unchecked);
        }
    }
    public void Collapse(string key){if(lazyRequests.Remove(key,out var request)){request.Cancel();request.Dispose();}if(data.Expanded.Remove(key)){Rebuild();RefreshRows();}}
    public void ExpandAll(){data.Expanded.UnionWith(data.Children.Keys);Rebuild();RefreshRows();}
    public async Task ExpandAllAsync(CancellationToken cancellationToken=default,int maxNodes=10000)
    {
        if(maxNodes<1)throw new ArgumentOutOfRangeException(nameof(maxNodes));
        var queue=new Queue<string>(roots.Select(x=>x.Key));int visited=0;
        while(queue.Count>0)
        {
            cancellationToken.ThrowIfCancellationRequested();if(++visited>maxNodes)throw new InvalidOperationException("Tree expansion node limit exceeded.");
            string key=queue.Dequeue();await ExpandAsync(key);
            if(data.Children.TryGetValue(key,out var children))foreach(var child in children)queue.Enqueue(child.Key);
        }
        Rebuild();RefreshRows();
    }
    public void CollapseAll(){data.Expanded.Clear();Rebuild();RefreshRows();}
    public bool ExpandTo(string key){if(!index.TryGetValue(key,out var node))return false;while(node.ParentKey is not null&&index.TryGetValue(node.ParentKey,out var parent)){data.Expanded.Add(parent.Key);node=parent;}Rebuild();RefreshRows();return SelectNode(key);}
    public bool SelectNode(string key){int row=data.Rows.FindIndex(x=>x.Node.Key==key);if(row<0)return false;CurrentCell=Columns.Count==0?null:Rows[row].Cells[0];if(CurrentCell is not null)FirstDisplayedScrollingRowIndex=Math.Max(0,row);return true;}
    public void SetFilter(Func<RTTreeNode,bool>? predicate)
    {
        filter=predicate;if(filter is null)data.VisibleKeys=null;else{var visible=new HashSet<string>(StringComparer.Ordinal);foreach(var node in index.Values.Where(filter)){var current=node;visible.Add(current.Key);while(current.ParentKey is not null&&index.TryGetValue(current.ParentKey,out var parent)){visible.Add(parent.Key);data.Expanded.Add(parent.Key);current=parent;}}data.VisibleKeys=visible;}Rebuild();RefreshRows();
    }
    public void SetChecked(string key,bool value,bool cascade)
    {
        if(!index.ContainsKey(key))throw new ArgumentException("Unknown node.",nameof(key));data.Checks[key]=value?CheckState.Checked:CheckState.Unchecked;
        if(cascade&&data.Children.TryGetValue(key,out var children))foreach(var child in children)SetChecked(child.Key,value,true);
        UpdateParentCheckState(index[key].ParentKey);Invalidate();
    }
    private void UpdateParentCheckState(string? parentKey)
    {
        if(parentKey is null||!data.Children.TryGetValue(parentKey,out var children))return;var states=children.Select(x=>data.Checks.GetValueOrDefault(x.Key)).Distinct().ToArray();
        data.Checks[parentKey]=states.Length==1?states[0]:CheckState.Indeterminate;UpdateParentCheckState(index[parentKey].ParentKey);
    }
    public bool MoveNode(string key,string? newParentKey)
    {
        if(!index.TryGetValue(key,out var node)||newParentKey==key||newParentKey is not null&&!index.ContainsKey(newParentKey))return false;
        if(newParentKey is not null){var p=index[newParentKey];while(true){if(p.Key==key)return false;if(p.ParentKey is null)break;p=index[p.ParentKey];}}
        index[key]=node with{ParentKey=newParentKey};RebuildHierarchy();Rebuild();RefreshRows();return true;
    }
    public object? SummarizeDescendants(string key,string column,RTSummaryKind kind)
    {
        if(!index.ContainsKey(key))throw new ArgumentException("Unknown node.",nameof(key));var nodes=Descendants(key).ToArray();if(kind==RTSummaryKind.Count)return nodes.Length;var values=nodes.Select(n=>n.Values.TryGetValue(column,out var v)?v:null).Where(v=>v is not null&&v!=DBNull.Value).ToArray();
        if(kind is RTSummaryKind.Sum or RTSummaryKind.Average){decimal sum=values.Sum(v=>Convert.ToDecimal(v,System.Globalization.CultureInfo.InvariantCulture));return kind==RTSummaryKind.Sum?sum:values.Length==0?null:sum/values.Length;}
        object? result=null;foreach(var v in values)if(result is null||(kind==RTSummaryKind.Minimum?Comparer<object>.Default.Compare(v!,result)<0:Comparer<object>.Default.Compare(v!,result)>0))result=v;return result;
    }
    private IEnumerable<RTTreeNode> Descendants(string key){if(!data.Children.TryGetValue(key,out var children))yield break;foreach(var child in children){yield return child;foreach(var d in Descendants(child.Key))yield return d;}}
    private void ApplyEditability(){ReadOnly=!allowNodeEditing;foreach(DataGridViewColumn c in Columns)c.ReadOnly=!allowNodeEditing||c.Name!=data.TreeColumn;}
    private void BeginTreeEdit(object? sender,DataGridViewCellCancelEventArgs e){if(!allowNodeEditing||e.RowIndex<0||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)e.Cancel=true;}
    private void PushTreeValue(object? sender,DataGridViewCellValueEventArgs e)
    {
        if(!allowNodeEditing||e.RowIndex<0||e.RowIndex>=data.Rows.Count||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)return;
        var node=data.Rows[e.RowIndex].Node;var values=node.Values.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);values[data.TreeColumn]=e.Value;var replacement=node with{Values=values};index[node.Key]=replacement;RebuildHierarchy();Rebuild();RefreshRows();NodeEdited?.Invoke(this,new RTTreeNodeEditedEventArgs(node,replacement));
    }
    public event EventHandler<RTTreeNodeEditedEventArgs>? NodeEdited;
    public event EventHandler<RTTreeNodeEventArgs>? NodeLoading;
    public event EventHandler<RTTreeNodeEventArgs>? NodeLoaded;
    private void CancelLazyRequests(){foreach(var request in lazyRequests.Values){request.Cancel();request.Dispose();}lazyRequests.Clear();}
    private void FormatTreeCell(object? sender,DataGridViewCellFormattingEventArgs e)
    {
        if(e.RowIndex<0||e.RowIndex>=data.Rows.Count||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)return;
        int level=data.Rows[e.RowIndex].Level;int image=NodeImageSelector?.Invoke(data.Rows[e.RowIndex].Node) is null?0:Math.Max(0,NodeImageSize)+4;
        int indent=Math.Max(0,level*Math.Max(0,IndentWidth)+image);
        e.CellStyle.Padding=RightToLeft==RightToLeft.Yes?new Padding(0,0,indent,0):new Padding(indent,0,0,0);
    }
    private void PaintTreeIcon(object? sender,DataGridViewCellPaintingEventArgs e)
    {
        if(e.RowIndex<0||e.RowIndex>=data.Rows.Count||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn||NodeImageSelector is null)return;
        var image=NodeImageSelector(data.Rows[e.RowIndex].Node);if(image is null)return;
        int size=Math.Min(Math.Max(8,NodeImageSize),Math.Max(8,e.CellBounds.Height-6));int level=data.Rows[e.RowIndex].Level;
        int baseIndent=level*Math.Max(0,IndentWidth);int x=RightToLeft==RightToLeft.Yes?e.CellBounds.Right-baseIndent-size-4:e.CellBounds.Left+baseIndent+4;int y=e.CellBounds.Top+(e.CellBounds.Height-size)/2;
        e.Paint(e.ClipBounds,DataGridViewPaintParts.All);e.Graphics.DrawImage(image,new Rectangle(x,y,size,size));e.Handled=true;
    }
    public IReadOnlyList<RTTreeNode> VisibleNodes()=>data.Rows.Select(x=>x.Node).ToArray();
    public bool TryGetNode(string key,out RTTreeNode? node){if(index.TryGetValue(key,out var value)){node=value;return true;}node=null;return false;}
    public IReadOnlyList<RTTreeNode> GetPath(string key)
    {
        if(!index.TryGetValue(key,out var node))return Array.Empty<RTTreeNode>();var path=new List<RTTreeNode>{node};
        while(node.ParentKey is not null&&index.TryGetValue(node.ParentKey,out var parent)){path.Add(parent);node=parent;}
        path.Reverse();return path;
    }
    private void Rebuild(){data.Rows.Clear();var stack=new Stack<(RTTreeNode Node,int Level)>();for(int i=roots.Length-1;i>=0;i--)stack.Push((roots[i],0));while(stack.TryPop(out var entry)){if(data.VisibleKeys is not null&&!data.VisibleKeys.Contains(entry.Node.Key))continue;data.Rows.Add(entry);if(data.Expanded.Contains(entry.Node.Key)&&data.Children.TryGetValue(entry.Node.Key,out var children))for(int i=children.Count-1;i>=0;i--)stack.Push((children[i],entry.Level+1));}}
    protected override void Dispose(bool disposing){if(disposing)CancelLazyRequests();base.Dispose(disposing);}
}
