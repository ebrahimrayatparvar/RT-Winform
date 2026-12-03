using System.ComponentModel;
using System.Text.Json;
using RT.WinForms.Core;
using RT.WinForms.Grid;

namespace RT.WinForms.TreeList;

public sealed record RTTreeNode(string Key,string? ParentKey,IReadOnlyDictionary<string,object?> Values);
public sealed record RTTreeSummary(string Column,RTSummaryKind Kind);
public sealed record RTTreeListLayoutState(string GridLayout,string[] ExpandedKeys,Dictionary<string,CheckState> Checks,string? SelectedKey,string? FilterText,int IndentWidth,bool ShowCheckBoxes);

public sealed class RTTreeNodeEventArgs:EventArgs
{
    public RTTreeNode Node{get;}
    public RTTreeNodeEventArgs(RTTreeNode node)=>Node=node;
}
public sealed class RTTreeNodeEditedEventArgs:EventArgs
{
    public RTTreeNode Node{get;}
    public string Column{get;}
    public object? OldValue{get;}
    public object? NewValue{get;}
    public RTTreeNodeEditedEventArgs(RTTreeNode node,string column,object? oldValue,object? newValue){Node=node;Column=column;OldValue=oldValue;NewValue=newValue;}
}
public sealed class RTTreeNodeCheckEventArgs:EventArgs
{
    public RTTreeNode Node{get;}
    public CheckState State{get;}
    public RTTreeNodeCheckEventArgs(RTTreeNode node,CheckState state){Node=node;State=state;}
}
public sealed class RTTreeNodeLoadFailedEventArgs:EventArgs
{
    public RTTreeNode Node{get;}
    public Exception Exception{get;}
    public RTTreeNodeLoadFailedEventArgs(RTTreeNode node,Exception exception){Node=node;Exception=exception;}
}

public class RTTreeList:RTGridControl
{
    private sealed class Source:IRTGridSource
    {
        public readonly List<(RTTreeNode Node,int Level)> Rows=new();
        public string TreeColumn="";
        public HashSet<string> Expanded=new(StringComparer.Ordinal);
        public Dictionary<string,List<RTTreeNode>> Children=new(StringComparer.Ordinal);
        public Dictionary<string,RTTreeNode> Index=new(StringComparer.Ordinal);
        public int RowCount=>Rows.Count;
        public object? GetValue(int row,string column)
        {
            var node=Rows[row].Node;return node.Values.TryGetValue(column,out var value)?value:null;
        }
    }

    private readonly Source data=new();
    private RTTreeNode[] roots=Array.Empty<RTTreeNode>();
    private RTGridColumn[] columnSpecs=Array.Empty<RTGridColumn>();
    private string? filterText;
    private Func<RTTreeNode,bool>? filterPredicate;
    private Func<RTTreeNode,bool>? mayHaveChildren;
    private Func<RTTreeNode,CancellationToken,Task<IEnumerable<RTTreeNode>>>? lazyLoader;
    private readonly HashSet<string> loaded=new(StringComparer.Ordinal);
    private readonly Dictionary<string,Task> loading=new(StringComparer.Ordinal);
    private readonly Dictionary<string,CheckState> checkStates=new(StringComparer.Ordinal);
    private readonly Dictionary<string,Image> icons=new(StringComparer.Ordinal);
    private int indentWidth=20;
    private bool showCheckBoxes;
    private bool allowNodeEditing;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public int VisibleNodeCount=>data.Rows.Count;
    [Browsable(false)]public string? SelectedKey=>CurrentCell is not null&&CurrentCell.RowIndex>=0&&CurrentCell.RowIndex<data.Rows.Count?data.Rows[CurrentCell.RowIndex].Node.Key:null;
    [Browsable(false)]public string TreeColumn=>data.TreeColumn;
    [DefaultValue(20)]public int IndentWidth{get=>indentWidth;set{indentWidth=Math.Clamp(value,8,80);Invalidate();}}
    [DefaultValue(false)]public bool ShowCheckBoxes{get=>showCheckBoxes;set{showCheckBoxes=value;Invalidate();}}
    [DefaultValue(false)]public bool AllowNodeEditing{get=>allowNodeEditing;set{allowNodeEditing=value;ApplyEditingMode();}}
    [Browsable(false)]public bool IsLazy=>lazyLoader is not null;

    public event EventHandler? StructureChanged;
    public event EventHandler<RTTreeNodeEventArgs>? NodeLoaded;
    public event EventHandler<RTTreeNodeLoadFailedEventArgs>? NodeLoadFailed;
    public event EventHandler<RTTreeNodeEditedEventArgs>? NodeEdited;
    public event EventHandler<RTTreeNodeCheckEventArgs>? NodeCheckStateChanged;

    public RTTreeList()
    {
        CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&e.RowIndex<data.Rows.Count&&e.ColumnIndex>=0&&Columns[e.ColumnIndex].Name==data.TreeColumn)Toggle(data.Rows[e.RowIndex].Node.Key);};
        CellPainting+=PaintTreeCell;CellMouseDown+=TreeMouseDown;CellValuePushed+=ValuePushed;CellBeginEdit+=BeginEdit;
        KeyDown+=TreeKeyDown;EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2;
    }

    public void SetNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,IEnumerable<RTTreeSummary>? summaries=null)
    {
        EnsureUi();ArgumentNullException.ThrowIfNull(nodes);ArgumentNullException.ThrowIfNull(columns);
        lazyLoader=null;mayHaveChildren=null;loaded.Clear();loading.Clear();
        Configure(nodes.ToArray(),columns.ToArray(),treeColumn);loaded.UnionWith(data.Index.Keys);
    }

    public void SetLazyNodesAsync(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,Func<RTTreeNode,bool> mayHaveChildren,Func<RTTreeNode,CancellationToken,Task<IEnumerable<RTTreeNode>>> loader)
    {
        EnsureUi();ArgumentNullException.ThrowIfNull(mayHaveChildren);ArgumentNullException.ThrowIfNull(loader);
        this.mayHaveChildren=mayHaveChildren;lazyLoader=loader;loaded.Clear();loading.Clear();
        Configure(nodes.ToArray(),columns.ToArray(),treeColumn);
        foreach(var node in data.Index.Values)if(!mayHaveChildren(node)||data.Children.ContainsKey(node.Key))loaded.Add(node.Key);
    }

    private void Configure(RTTreeNode[] items,RTGridColumn[] specs,string treeColumn)
    {
        ValidateNodes(items,specs,treeColumn);columnSpecs=specs;data.TreeColumn=treeColumn;filterText=null;filterPredicate=null;checkStates.Clear();icons.Clear();data.Expanded.Clear();
        BuildIndex(items);Rebuild();SetSource(data,specs);ApplyEditingMode();StructureChanged?.Invoke(this,EventArgs.Empty);
    }

    private static void ValidateNodes(RTTreeNode[] items,RTGridColumn[] specs,string treeColumn)
    {
        if(!specs.Any(c=>c.Key==treeColumn&&c.ValueType==typeof(string)))throw new ArgumentException("Tree column must be a string column.",nameof(treeColumn));
        if(items.Any(n=>string.IsNullOrWhiteSpace(n.Key))||items.Select(n=>n.Key).Distinct(StringComparer.Ordinal).Count()!=items.Length)throw new ArgumentException("Tree node keys must be nonempty and unique.",nameof(items));
        var index=items.ToDictionary(n=>n.Key,StringComparer.Ordinal);if(items.Any(n=>n.ParentKey is not null&&!index.ContainsKey(n.ParentKey)))throw new ArgumentException("Every parent key must exist.",nameof(items));
        var children=items.Where(n=>n.ParentKey is not null).GroupBy(n=>n.ParentKey!,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToArray(),StringComparer.Ordinal);
        int visited=0;var stack=new Stack<RTTreeNode>(items.Where(x=>x.ParentKey is null));
        while(stack.TryPop(out var node)){visited++;if(children.TryGetValue(node.Key,out var list))foreach(var child in list)stack.Push(child);}
        if(visited!=items.Length)throw new ArgumentException("Tree cycles are not supported.",nameof(items));
    }

    private void BuildIndex(IEnumerable<RTTreeNode> items)
    {
        var array=items.ToArray();data.Index=array.ToDictionary(x=>x.Key,StringComparer.Ordinal);
        data.Children=array.Where(x=>x.ParentKey is not null).GroupBy(x=>x.ParentKey!,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.ToList(),StringComparer.Ordinal);
        roots=array.Where(x=>x.ParentKey is null).ToArray();
    }

    public void SetFilter(string? text){filterText=string.IsNullOrWhiteSpace(text)?null:text.Trim();filterPredicate=null;RefreshStructure(false);}
    public void SetFilter(Func<RTTreeNode,bool>? predicate){filterPredicate=predicate;filterText=null;RefreshStructure(false);}
    public void ClearFilter(){filterText=null;filterPredicate=null;RefreshStructure(false);}

    public void Toggle(string key)
    {
        EnsureUi();if(!data.Index.TryGetValue(key,out var node)||!HasPotentialChildren(node))return;
        if(data.Expanded.Contains(key))Collapse(key);else Expand(key);
    }
    public void Expand(string key)
    {
        EnsureUi();if(!data.Index.TryGetValue(key,out var node)||!HasPotentialChildren(node))return;
        if(data.Expanded.Add(key)){RefreshStructure();StartLazyLoad(node);}
        else if(IsLazy&&!loaded.Contains(key))StartLazyLoad(node);
    }
    public async Task ExpandAsync(string key,CancellationToken cancellationToken=default)
    {
        EnsureUi();if(!data.Index.TryGetValue(key,out var node)||!HasPotentialChildren(node))return;
        data.Expanded.Add(key);await EnsureLoadedAsync(node,cancellationToken);RefreshStructure();
    }
    public void Collapse(string key){EnsureUi();if(data.Expanded.Remove(key))RefreshStructure();}
    public void ExpandAll(){EnsureUi();data.Expanded.UnionWith(data.Index.Values.Where(HasPotentialChildren).Select(x=>x.Key));RefreshStructure();}
    public void CollapseAll(){EnsureUi();data.Expanded.Clear();RefreshStructure();}

    public async Task ExpandAllAsync(CancellationToken cancellationToken=default,int maxNodes=10000)
    {
        EnsureUi();if(maxNodes<1)throw new ArgumentOutOfRangeException(nameof(maxNodes));
        var queue=new Queue<RTTreeNode>(roots);var seen=new HashSet<string>(StringComparer.Ordinal);int count=0;
        while(queue.Count>0)
        {
            cancellationToken.ThrowIfCancellationRequested();var node=queue.Dequeue();if(!seen.Add(node.Key))continue;if(++count>maxNodes)throw new InvalidOperationException("Tree expansion exceeded the configured node limit.");
            if(HasPotentialChildren(node)){data.Expanded.Add(node.Key);await EnsureLoadedAsync(node,cancellationToken);}
            if(data.Children.TryGetValue(node.Key,out var children))foreach(var child in children)queue.Enqueue(child);
        }
        RefreshStructure();
    }

    private async void StartLazyLoad(RTTreeNode node)
    {
        try{await EnsureLoadedAsync(node,CancellationToken.None);RefreshStructure();}
        catch(Exception ex){NodeLoadFailed?.Invoke(this,new RTTreeNodeLoadFailedEventArgs(node,ex));}
    }

    private async Task EnsureLoadedAsync(RTTreeNode parent,CancellationToken cancellationToken)
    {
        if(lazyLoader is null||loaded.Contains(parent.Key)||!HasPotentialChildren(parent))return;
        if(loading.TryGetValue(parent.Key,out var existing)){await existing;return;}
        async Task Load()
        {
            await Task.Yield();
            try
            {
                var received=(await lazyLoader(parent,cancellationToken))?.ToArray()??Array.Empty<RTTreeNode>();cancellationToken.ThrowIfCancellationRequested();
                var normalized=received.Select(x=>x with{ParentKey=parent.Key}).ToArray();
                if(normalized.Any(x=>string.IsNullOrWhiteSpace(x.Key))||normalized.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=normalized.Length||normalized.Any(x=>data.Index.ContainsKey(x.Key)))throw new InvalidOperationException("Lazy-loaded child keys must be unique and new.");
                var list=data.Children.TryGetValue(parent.Key,out var current)?current:new List<RTTreeNode>();list.AddRange(normalized);data.Children[parent.Key]=list;
                foreach(var child in normalized){data.Index[child.Key]=child;if(!checkStates.ContainsKey(child.Key)&&checkStates.TryGetValue(parent.Key,out var parentState)&&parentState!=CheckState.Indeterminate)checkStates[child.Key]=parentState;}
                loaded.Add(parent.Key);RefreshStructure();NodeLoaded?.Invoke(this,new RTTreeNodeEventArgs(parent));
            }
            finally{loading.Remove(parent.Key);}
        }
        var task=Load();loading[parent.Key]=task;await task;
    }

    private bool HasPotentialChildren(RTTreeNode node)=>data.Children.TryGetValue(node.Key,out var children)&&children.Count>0||mayHaveChildren?.Invoke(node)==true&&!loaded.Contains(node.Key);

    public IReadOnlyList<RTTreeNode> VisibleNodes()=>data.Rows.Select(x=>x.Node).ToArray();
    public IReadOnlyList<RTTreeNode> SelectedNodes()=>SelectedRows.Cast<DataGridViewRow>().Where(r=>r.Index>=0&&r.Index<data.Rows.Count).Select(r=>data.Rows[r.Index].Node).ToArray();

    public IReadOnlyList<RTTreeNode> GetPath(string key)
    {
        if(!data.Index.TryGetValue(key,out var node))return Array.Empty<RTTreeNode>();var result=new List<RTTreeNode>();
        while(true)
        {
            result.Add(node);
            if(node.ParentKey is null||!data.Index.TryGetValue(node.ParentKey,out var parent))break;
            node=parent;
        }
        result.Reverse();return result;
    }

    public bool SelectNode(string key)
    {
        EnsureUi();if(!data.Index.ContainsKey(key))return false;
        foreach(var ancestor in GetPath(key).TakeWhile(x=>x.Key!=key))data.Expanded.Add(ancestor.Key);
        RefreshStructure(false);int row=data.Rows.FindIndex(x=>x.Node.Key.Equals(key,StringComparison.Ordinal));if(row<0)return false;
        int col=Math.Max(0,Columns.Cast<DataGridViewColumn>().FirstOrDefault(x=>x.Visible)?.Index??0);CurrentCell=Rows[row].Cells[col];Rows[row].Selected=true;return true;
    }

    public bool MoveNode(string sourceKey,string? targetParentKey)
    {
        EnsureUi();if(!data.Index.TryGetValue(sourceKey,out var source))return false;if(targetParentKey==sourceKey)return false;
        RTTreeNode? target=null;if(targetParentKey is not null&&!data.Index.TryGetValue(targetParentKey,out target))return false;
        for(var cursor=target;cursor is not null;){if(cursor.Key==sourceKey)return false;cursor=cursor.ParentKey is not null&&data.Index.TryGetValue(cursor.ParentKey,out var p)?p:null;}
        if(source.ParentKey==targetParentKey)return true;
        RemoveFromParent(source);var moved=source with{ParentKey=targetParentKey};ReplaceNode(source,moved);
        if(targetParentKey is null)roots=roots.Append(moved).ToArray();else{if(!data.Children.TryGetValue(targetParentKey,out var list))data.Children[targetParentKey]=list=new List<RTTreeNode>();list.Add(moved);data.Expanded.Add(targetParentKey);}
        RefreshStructure();StructureChanged?.Invoke(this,EventArgs.Empty);return true;
    }

    private void RemoveFromParent(RTTreeNode node)
    {
        if(node.ParentKey is null)roots=roots.Where(x=>x.Key!=node.Key).ToArray();
        else if(data.Children.TryGetValue(node.ParentKey,out var list)){list.RemoveAll(x=>x.Key==node.Key);if(list.Count==0)data.Children.Remove(node.ParentKey);}
    }
    private void ReplaceNode(RTTreeNode oldNode,RTTreeNode newNode)
    {
        data.Index[newNode.Key]=newNode;
        if(oldNode.ParentKey is null){for(int i=0;i<roots.Length;i++)if(roots[i].Key==oldNode.Key)roots[i]=newNode;}
        else if(data.Children.TryGetValue(oldNode.ParentKey,out var siblings)){int i=siblings.FindIndex(x=>x.Key==oldNode.Key);if(i>=0)siblings[i]=newNode;}
    }

    public void SetNodeIcon(string key,Image? image){if(!data.Index.ContainsKey(key))throw new ArgumentException("Unknown node.",nameof(key));if(image is null)icons.Remove(key);else icons[key]=image;Invalidate();}
    public Image? GetNodeIcon(string key)=>icons.TryGetValue(key,out var image)?image:null;

    public CheckState GetNodeCheckState(string key)=>checkStates.TryGetValue(key,out var state)?state:CheckState.Unchecked;
    public void ToggleNodeCheckState(string key){SetNodeCheckState(key,GetNodeCheckState(key)==CheckState.Checked?CheckState.Unchecked:CheckState.Checked);}
    public void SetNodeCheckState(string key,CheckState state,bool cascadeChildren=true,bool cascadeParents=true)
    {
        EnsureUi();if(!data.Index.TryGetValue(key,out var node))throw new ArgumentException("Unknown node.",nameof(key));
        SetCheck(node,state,cascadeChildren);
        if(cascadeParents)UpdateParentChecks(node.ParentKey);
        Invalidate();
    }
    private void SetCheck(RTTreeNode node,CheckState state,bool children)
    {
        if(GetNodeCheckState(node.Key)!=state){checkStates[node.Key]=state;NodeCheckStateChanged?.Invoke(this,new RTTreeNodeCheckEventArgs(node,state));}
        if(children&&data.Children.TryGetValue(node.Key,out var list))foreach(var child in list)SetCheck(child,state,true);
    }
    private void UpdateParentChecks(string? parentKey)
    {
        while(parentKey is not null&&data.Index.TryGetValue(parentKey,out var parent))
        {
            var childStates=data.Children.TryGetValue(parentKey,out var list)?list.Select(x=>GetNodeCheckState(x.Key)).ToArray():Array.Empty<CheckState>();
            var next=childStates.Length==0?GetNodeCheckState(parentKey):childStates.All(x=>x==CheckState.Checked)?CheckState.Checked:childStates.All(x=>x==CheckState.Unchecked)?CheckState.Unchecked:CheckState.Indeterminate;
            if(GetNodeCheckState(parentKey)!=next){checkStates[parentKey]=next;NodeCheckStateChanged?.Invoke(this,new RTTreeNodeCheckEventArgs(parent,next));}
            parentKey=parent.ParentKey;
        }
    }

    public object? Summarize(string key,string column,RTSummaryKind kind)
    {
        if(!data.Index.TryGetValue(key,out var node))throw new ArgumentException("Unknown node.",nameof(key));
        var rows=DescendantsAndSelf(node).Select(n=>n.Values.TryGetValue(column,out var v)?v:null).Where(v=>v is not null&&v!=DBNull.Value).ToArray();
        if(kind==RTSummaryKind.Count)return rows.Length;var decimals=rows.Select(v=>Convert.ToDecimal(v,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        return kind switch{RTSummaryKind.Sum=>decimals.Sum(),RTSummaryKind.Average=>decimals.Length==0?null:decimals.Average(),RTSummaryKind.Minimum=>decimals.Length==0?null:decimals.Min(),RTSummaryKind.Maximum=>decimals.Length==0?null:decimals.Max(),_=>null};
    }
    private IEnumerable<RTTreeNode> DescendantsAndSelf(RTTreeNode node)
    {
        var stack=new Stack<RTTreeNode>();stack.Push(node);while(stack.TryPop(out var current)){yield return current;if(data.Children.TryGetValue(current.Key,out var children))for(int i=children.Count-1;i>=0;i--)stack.Push(children[i]);}
    }

    public string CaptureLayout()
    {
        var state=new RTTreeListLayoutState(RTGridLayout.Capture(this),data.Expanded.ToArray(),checkStates.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal),SelectedKey,filterText,IndentWidth,ShowCheckBoxes);
        return JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true});
    }
    public void RestoreLayout(string json)
    {
        EnsureUi();var state=JsonSerializer.Deserialize<RTTreeListLayoutState>(json)??throw new ArgumentException("Invalid tree layout.",nameof(json));
        RTGridLayout.Restore(this,state.GridLayout);data.Expanded.Clear();data.Expanded.UnionWith((state.ExpandedKeys??Array.Empty<string>()).Where(data.Index.ContainsKey));
        checkStates.Clear();foreach(var pair in state.Checks??new Dictionary<string,CheckState>(StringComparer.Ordinal))if(data.Index.ContainsKey(pair.Key))checkStates[pair.Key]=pair.Value;
        indentWidth=Math.Clamp(state.IndentWidth,8,80);showCheckBoxes=state.ShowCheckBoxes;filterText=string.IsNullOrWhiteSpace(state.FilterText)?null:state.FilterText;filterPredicate=null;RefreshStructure(false);
        if(state.SelectedKey is not null)SelectNode(state.SelectedKey);
    }
    public void SaveLayout(string path){var full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,CaptureLayout());}
    public bool TryLoadLayout(string path){if(!File.Exists(path))return false;try{RestoreLayout(File.ReadAllText(path));return true;}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException){return false;}}

    private HashSet<string>? BuildMatchSet()
    {
        if(filterText is null&&filterPredicate is null)return null;var matched=new HashSet<string>(StringComparer.Ordinal);
        var order=new List<RTTreeNode>();var stack=new Stack<RTTreeNode>(roots.AsEnumerable().Reverse());
        while(stack.TryPop(out var node)){order.Add(node);if(data.Children.TryGetValue(node.Key,out var children))for(int i=children.Count-1;i>=0;i--)stack.Push(children[i]);}
        for(int i=order.Count-1;i>=0;i--)
        {
            var node=order[i];bool direct=filterPredicate?.Invoke(node)==true||filterText is not null&&node.Values.Values.Any(v=>(Convert.ToString(v,System.Globalization.CultureInfo.CurrentCulture)??"").Contains(filterText,StringComparison.CurrentCultureIgnoreCase));
            bool descendant=data.Children.TryGetValue(node.Key,out var children)&&children.Any(c=>matched.Contains(c.Key));
            bool unknown=IsLazy&&!loaded.Contains(node.Key)&&mayHaveChildren?.Invoke(node)==true;
            if(direct||descendant||unknown)matched.Add(node.Key);
        }
        return matched;
    }

    private void Rebuild()
    {
        data.Rows.Clear();var matches=BuildMatchSet();var stack=new Stack<(RTTreeNode Node,int Level)>();
        for(int i=roots.Length-1;i>=0;i--)if(matches is null||matches.Contains(roots[i].Key))stack.Push((roots[i],0));
        while(stack.TryPop(out var entry))
        {
            data.Rows.Add(entry);bool expand=data.Expanded.Contains(entry.Node.Key)||matches is not null;
            if(expand&&data.Children.TryGetValue(entry.Node.Key,out var children))for(int i=children.Count-1;i>=0;i--)if(matches is null||matches.Contains(children[i].Key))stack.Push((children[i],entry.Level+1));
        }
    }

    private void RefreshStructure(bool raise=true)
    {
        string? selected=SelectedKey;Rebuild();RefreshRows();if(selected is not null)SelectVisibleWithoutRebuild(selected);Invalidate();if(raise)StructureChanged?.Invoke(this,EventArgs.Empty);
    }
    private void SelectVisibleWithoutRebuild(string key)
    {
        int row=data.Rows.FindIndex(x=>x.Node.Key==key);if(row<0||Columns.Count==0)return;int col=Columns.Cast<DataGridViewColumn>().FirstOrDefault(x=>x.Visible)?.Index??0;CurrentCell=Rows[row].Cells[col];
    }

    private void ApplyEditingMode()
    {
        ReadOnly=!allowNodeEditing;if(Columns.Count==0)return;foreach(DataGridViewColumn column in Columns)column.ReadOnly=!allowNodeEditing||column.Name!=data.TreeColumn;
    }
    private void BeginEdit(object? sender,DataGridViewCellCancelEventArgs e){if(!allowNodeEditing||e.RowIndex<0||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)e.Cancel=true;}
    private void ValuePushed(object? sender,DataGridViewCellValueEventArgs e)
    {
        if(!allowNodeEditing||e.RowIndex<0||e.RowIndex>=data.Rows.Count||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)return;
        var old=data.Rows[e.RowIndex].Node;var values=old.Values.ToDictionary(x=>x.Key,x=>x.Value,StringComparer.Ordinal);values.TryGetValue(data.TreeColumn,out var previous);string next=Convert.ToString(e.Value,System.Globalization.CultureInfo.CurrentCulture)??"";
        values[data.TreeColumn]=next;var updated=old with{Values=values};ReplaceNode(old,updated);RefreshStructure(false);NodeEdited?.Invoke(this,new RTTreeNodeEditedEventArgs(updated,data.TreeColumn,previous,next));
    }

    private void TreeKeyDown(object? sender,KeyEventArgs e)
    {
        if(SelectedKey is not string key||!data.Index.TryGetValue(key,out var node))return;
        if(e.KeyCode==Keys.Right){if(data.Expanded.Contains(key)&&data.Children.TryGetValue(key,out var children)&&children.Count>0)SelectNode(children[0].Key);else Expand(key);e.Handled=true;}
        else if(e.KeyCode==Keys.Left){if(data.Expanded.Contains(key))Collapse(key);else if(node.ParentKey is not null)SelectNode(node.ParentKey);e.Handled=true;}
        else if(e.KeyCode==Keys.Space&&showCheckBoxes){ToggleNodeCheckState(key);e.Handled=true;e.SuppressKeyPress=true;}
    }

    private void TreeMouseDown(object? sender,DataGridViewCellMouseEventArgs e)
    {
        if(e.RowIndex<0||e.RowIndex>=data.Rows.Count||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)return;
        var parts=TreeParts(e.RowIndex,e.ColumnIndex);var point=new Point(e.X+GetCellDisplayRectangle(e.ColumnIndex,e.RowIndex,false).Left,e.Y+GetCellDisplayRectangle(e.ColumnIndex,e.RowIndex,false).Top);
        var node=data.Rows[e.RowIndex].Node;
        if(parts.Expand.Contains(point)){Toggle(node.Key);return;}if(showCheckBoxes&&parts.Check.Contains(point)){ToggleNodeCheckState(node.Key);return;}
    }

    private (Rectangle Expand,Rectangle Check,Rectangle Icon,Rectangle Text) TreeParts(int row,int column)
    {
        var cell=GetCellDisplayRectangle(column,row,false);int level=data.Rows[row].Level,unit=Math.Max(14,LogicalToDeviceUnits(16)),indent=level*LogicalToDeviceUnits(indentWidth);bool rtl=RightToLeft==RightToLeft.Yes;
        int cursor=rtl?cell.Right-4-indent:cell.Left+4+indent;
        Rectangle Take(bool enabled)
        {
            if(!enabled)return Rectangle.Empty;var r=rtl?new Rectangle(cursor-unit,cell.Top+(cell.Height-unit)/2,unit,unit):new Rectangle(cursor,cell.Top+(cell.Height-unit)/2,unit,unit);cursor+=rtl?-unit-2:unit+2;return r;
        }
        var expand=Take(true);var check=Take(showCheckBoxes);var icon=Take(icons.ContainsKey(data.Rows[row].Node.Key));
        var text=rtl?new Rectangle(cell.Left+4,cell.Top,Math.Max(1,cursor-cell.Left-6),cell.Height):new Rectangle(cursor,cell.Top,Math.Max(1,cell.Right-cursor-4),cell.Height);
        return(expand,check,icon,text);
    }

    private void PaintTreeCell(object? sender,DataGridViewCellPaintingEventArgs e)
    {
        if(e.RowIndex<0||e.RowIndex>=data.Rows.Count||e.ColumnIndex<0||Columns[e.ColumnIndex].Name!=data.TreeColumn)return;
        e.Paint(e.ClipBounds,e.PaintParts&~DataGridViewPaintParts.ContentForeground);var node=data.Rows[e.RowIndex].Node;var parts=TreeParts(e.RowIndex,e.ColumnIndex);var theme=RTThemeManager.Current;
        if(HasPotentialChildren(node)){string glyph=data.Expanded.Contains(node.Key)?"▾":"▸";TextRenderer.DrawText(e.Graphics,glyph,Font,parts.Expand,theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
        if(showCheckBoxes){string glyph=GetNodeCheckState(node.Key) switch{CheckState.Checked=>"☑",CheckState.Indeterminate=>"◩",_=>"☐"};TextRenderer.DrawText(e.Graphics,glyph,Font,parts.Check,theme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
        if(icons.TryGetValue(node.Key,out var image)&&!parts.Icon.IsEmpty)e.Graphics.DrawImage(image,parts.Icon);
        string text=Convert.ToString(node.Values.TryGetValue(data.TreeColumn,out var value)?value:null,System.Globalization.CultureInfo.CurrentCulture)??"";
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);TextRenderer.DrawText(e.Graphics,text,e.CellStyle.Font??Font,parts.Text,e.CellStyle.ForeColor,flags);e.Handled=true;
    }

    private void EnsureUi(){if(InvokeRequired)throw new InvalidOperationException("RTTreeList must be mutated on the WinForms UI thread.");}
}
