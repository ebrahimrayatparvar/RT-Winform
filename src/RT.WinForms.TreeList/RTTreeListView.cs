using System.ComponentModel;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.TreeList;

public class RTTreeListView:UserControl
{
    private readonly RTTreeList tree=new(){Dock=DockStyle.Fill};
    private readonly FlowLayoutPanel toolbar=new(){Dock=DockStyle.Top,Height=40,WrapContents=false,AutoScroll=true,Padding=new Padding(3)};
    private readonly TextBox search=new(){Width=220,PlaceholderText="Search tree…"};
    private readonly Button expand=new(){Text="Expand all",AutoSize=true};
    private readonly Button collapse=new(){Text="Collapse all",AutoSize=true};
    private readonly Button clear=new(){Text="Clear",AutoSize=true};
    private readonly Label path=new(){Dock=DockStyle.Bottom,Height=26,TextAlign=ContentAlignment.MiddleLeft};
    private readonly Label status=new(){AutoSize=true,Margin=new Padding(10,8,2,0)};
    private readonly System.Windows.Forms.Timer debounce=new(){Interval=250};
    private string[] searchColumns=Array.Empty<string>();
    private CancellationTokenSource? expandRequest;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTTreeList Tree=>tree;
    [DefaultValue(250)]public int SearchDelay{get=>debounce.Interval;set=>debounce.Interval=Math.Clamp(value,50,5000);}
    [DefaultValue("")]public string SearchText{get=>search.Text;set=>search.Text=value??string.Empty;}
    public event EventHandler? SearchChanged;

    public RTTreeListView()
    {
        Controls.Add(tree);Controls.Add(path);Controls.Add(toolbar);toolbar.Controls.AddRange(new Control[]{search,expand,collapse,clear,status});
        search.TextChanged+=(_,_)=>{debounce.Stop();debounce.Start();};debounce.Tick+=(_,_)=>{debounce.Stop();ApplySearch();};
        clear.Click+=(_,_)=>search.Clear();collapse.Click+=(_,_)=>{CancelExpand();tree.CollapseAll();UpdateStatus();};
        expand.Click+=async(_,_)=>await ExpandAllAsync();
        tree.SelectionChanged+=(_,_)=>UpdatePath();tree.NodeLoaded+=(_,_)=>UpdateStatus();
        RTThemeManager.Changed+=ThemeChanged;RTCalendar.Changed+=CalendarChanged;ApplyTheme();
    }

    public void SetNodes(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,IEnumerable<string>? searchableColumns=null)
    {
        var specs=columns.ToArray();tree.SetNodes(nodes,specs,treeColumn);searchColumns=(searchableColumns??specs.Select(x=>x.Key)).Distinct(StringComparer.Ordinal).ToArray();ValidateSearchColumns(specs);UpdateStatus();UpdatePath();
    }
    public void SetLazyNodesAsync(IEnumerable<RTTreeNode> nodes,IEnumerable<RTGridColumn> columns,string treeColumn,Func<RTTreeNode,bool> mayHaveChildren,Func<RTTreeNode,CancellationToken,Task<IEnumerable<RTTreeNode>>> loader,IEnumerable<string>? searchableColumns=null)
    {
        var specs=columns.ToArray();tree.SetLazyNodesAsync(nodes,specs,treeColumn,mayHaveChildren,loader);searchColumns=(searchableColumns??specs.Select(x=>x.Key)).Distinct(StringComparer.Ordinal).ToArray();ValidateSearchColumns(specs);UpdateStatus();UpdatePath();
    }
    private void ValidateSearchColumns(RTGridColumn[] columns){if(searchColumns.Any(k=>!columns.Any(c=>c.Key==k)))throw new ArgumentException("Unknown search column.");}
    private void ApplySearch()
    {
        string term=search.Text.Trim();
        if(term.Length==0)tree.SetFilter(null);
        else tree.SetFilter(node=>searchColumns.Any(key=>node.Values.TryGetValue(key,out var value)&&(Convert.ToString(value,System.Globalization.CultureInfo.CurrentCulture)??string.Empty).Contains(term,StringComparison.CurrentCultureIgnoreCase)));
        UpdateStatus();SearchChanged?.Invoke(this,EventArgs.Empty);
    }
    public async Task ExpandAllAsync(int maxNodes=10000)
    {
        CancelExpand();expandRequest=new CancellationTokenSource();expand.Enabled=false;status.Text="Loading…";
        try{await tree.ExpandAllAsync(expandRequest.Token,maxNodes);}
        catch(OperationCanceledException){}
        finally{expand.Enabled=true;expandRequest?.Dispose();expandRequest=null;UpdateStatus();}
    }
    private void CancelExpand(){if(expandRequest is null)return;expandRequest.Cancel();}
    private void UpdateStatus()=>status.Text=$"{tree.VisibleNodes().Count:N0} nodes";
    private void UpdatePath()
    {
        if(tree.SelectedKey is not string key){path.Text=string.Empty;return;}
        var nodes=tree.GetPath(key);path.Text=string.Join(RightToLeft==RightToLeft.Yes?" ‹ ":" › ",nodes.Select(n=>n.Values.Values.FirstOrDefault()?.ToString()??n.Key));
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void CalendarChanged(object? s,EventArgs e)=>UpdatePath();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=toolbar.BackColor=path.BackColor=t.Surface;ForeColor=path.ForeColor=status.ForeColor=t.Text;search.BackColor=t.Surface;search.ForeColor=t.Text;}
    protected override void Dispose(bool disposing){if(disposing){CancelExpand();expandRequest?.Dispose();debounce.Dispose();RTThemeManager.Changed-=ThemeChanged;RTCalendar.Changed-=CalendarChanged;}base.Dispose(disposing);}
}