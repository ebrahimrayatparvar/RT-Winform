using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTConditionalRule(string Column,Func<object?,bool> Predicate,Color ForeColor,Color BackColor);
public sealed class RTGridView<T>:UserControl
{
    private readonly RTGridControl grid=new(){Dock=DockStyle.Fill};
    private readonly FlowLayoutPanel bar=new(){Dock=DockStyle.Top,Height=40,AutoScroll=true,WrapContents=false};
    private readonly Label footer=new(){Dock=DockStyle.Bottom,Height=28,TextAlign=ContentAlignment.MiddleLeft};
    private readonly TextBox search=new(){Width=180,PlaceholderText="Search..."};
    private readonly Dictionary<string,RTFilter> filters=new(StringComparer.Ordinal);
    private readonly Dictionary<string,HashSet<object?>> distinctFilters=new(StringComparer.Ordinal);
    private readonly List<RTSort> sorts=new();
    private readonly List<RTConditionalRule> rules=new();
    private readonly Dictionary<string,RTSummaryKind> summaries=new();
    private readonly List<string> groupColumns=new();
    private RTMemoryGridSource<T>? source;
    private IReadOnlyDictionary<string,Func<T,object?>>? selectors;
    private RTGridColumn[] columns=Array.Empty<RTGridColumn>();
    private RTNestedGridSource? nested;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTGridControl Grid=>grid;
    [DefaultValue("")]public string SearchText{get=>search.Text;set=>search.Text=value??"";}
    public RTGridView()
    {
        Controls.Add(grid);Controls.Add(footer);Controls.Add(bar);
        bar.Controls.Add(search);search.TextChanged+=(_,_)=>RefreshView();
        AddButton("Columns",()=>grid.ShowColumnChooser(this));
        AddButton("Clear filters",()=>{filters.Clear();distinctFilters.Clear();search.Clear();RefreshView();});
        AddButton("Ungroup",()=>{groupColumns.Clear();RefreshView();});
        grid.ColumnHeaderMouseClick+=HeaderClick;
        grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&nested is not null&&nested.IsGroupRow(e.RowIndex)){nested.Toggle(e.RowIndex);grid.RefreshRows();}};
        grid.CellFormatting+=FormatCell;
        RTThemeManager.Changed+=ThemeChanged;RTCalendar.Changed+=CalendarChanged;ApplyTheme();
    }
    private void AddButton(string text,Action action){var b=new Button{Text=text,AutoSize=true};b.Click+=(_,_)=>action();bar.Controls.Add(b);}
    public void Bind(IReadOnlyList<T> rows,IReadOnlyDictionary<string,Func<T,object?>> accessors,IEnumerable<RTGridColumn> definitions)
    {
        columns=definitions.ToArray();selectors=accessors;source=new RTMemoryGridSource<T>(rows,accessors);
        filters.Clear();distinctFilters.Clear();sorts.Clear();summaries.Clear();rules.Clear();groupColumns.Clear();nested=null;search.Clear();
        grid.SetSource(source,columns);UpdateFooter();
    }
    public void SetFilter(RTFilter filter){EnsureColumn(filter.Column);filters[filter.Column]=filter;RefreshView();}
    public void SetSorts(IEnumerable<RTSort> values){var list=values.ToArray();foreach(var s in list)EnsureColumn(s.Column);sorts.Clear();sorts.AddRange(list);RefreshView();}
    public void SetGroup(string? column)=>SetGroups(column is null?Array.Empty<string>():new[]{column});
    public void SetGroups(IEnumerable<string> values)
    {
        var list=values.Distinct(StringComparer.Ordinal).ToArray();
        foreach(var key in list){EnsureColumn(key);if(columns.Single(c=>c.Key==key).ValueType!=typeof(string))throw new ArgumentException("Grouping columns must currently be strings.");}
        groupColumns.Clear();groupColumns.AddRange(list);RefreshView();
    }
    public void SetSummary(string column,RTSummaryKind kind){EnsureColumn(column);summaries[column]=kind;RefreshView();}
    public void AddConditionalRule(RTConditionalRule rule){EnsureColumn(rule.Column);rules.Add(rule);grid.Invalidate();}
    private void EnsureColumn(string key){if(!columns.Any(c=>c.Key==key))throw new ArgumentException("Unknown column.",nameof(key));}
    private void HeaderClick(object? sender,DataGridViewCellMouseEventArgs e)
    {
        if(source is null||e.ColumnIndex<0)return;string key=grid.Columns[e.ColumnIndex].Name;
        if(e.Button==MouseButtons.Right){ShowColumnMenu(key);return;}
        if(e.Button!=MouseButtons.Left)return;
        var old=sorts.FindIndex(s=>s.Column==key);bool descending=old>=0&&!sorts[old].Descending;
        if((ModifierKeys&Keys.Shift)==0)sorts.Clear();else if(old>=0)sorts.RemoveAt(old);
        sorts.Add(new RTSort(key,descending));RefreshView();
    }
    private void ShowColumnMenu(string key)
    {
        using var dialog=new Form{Text="Column: "+key,StartPosition=FormStartPosition.CenterParent,Width=330,Height=300,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false};
        var choices=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(8),AutoScroll=true,WrapContents=false};
        void Command(string caption,Action action){var b=new Button{Text=caption,Width=280,Height=32};b.Click+=(_,_)=>{dialog.Close();action();};choices.Controls.Add(b);}
        Command("Filter...",()=>EditFilter(key));
        Command("Select values...",()=>EditDistinctFilter(key));
        if(columns.Single(c=>c.Key==key).ValueType==typeof(string))Command(groupColumns.Contains(key)?"Remove from grouping":"Add to grouping",()=>{if(!groupColumns.Remove(key))groupColumns.Add(key);RefreshView();});
        Command(grid.Columns[key]!.Frozen?"Unpin column":"Pin column",()=>{var c=grid.Columns[key]!;c.Frozen=!c.Frozen;});
        Command("Clear column filters",()=>{filters.Remove(key);distinctFilters.Remove(key);RefreshView();});
        Command("Clear sorting",()=>{sorts.RemoveAll(x=>x.Column==key);RefreshView();});
        dialog.Controls.Add(choices);dialog.ShowDialog(this);
    }
    private void EditFilter(string key)
    {filters.TryGetValue(key,out var initial);if(!RTGridFilterDialog.TryEdit(this,columns.Single(c=>c.Key==key),initial,out var filter))return;if(filter is null)filters.Remove(key);else filters[key]=filter;RefreshView();}
    private void EditDistinctFilter(string key)
    {
        if(source is null)return;
        var values=Enumerable.Range(0,source.RowCount).Select(i=>source.GetValue(i,key)).Distinct().OrderBy(x=>Convert.ToString(x)).Take(5000).ToArray();
        distinctFilters.TryGetValue(key,out var initial);
        if(!RTDistinctFilterDialog.TrySelect(this,key,values,initial,out var selected))return;
        if(selected is null||selected.Count==values.Length)distinctFilters.Remove(key);else distinctFilters[key]=selected;
        RefreshView();
    }
    private void RefreshView()
    {
        if(source is null||selectors is null)return;
        var layout=RTGridLayout.Capture(grid);
        var typed=RTGridQuery.Compile(selectors,filters.Values);string term=search.Text.Trim();
        bool Predicate(T item)
        {
            if(!typed(item))return false;
            foreach(var pair in distinctFilters){var value=selectors[pair.Key](item);if(!pair.Value.Contains(value))return false;}
            if(term.Length>0&&!columns.Any(c=>selectors[c.Key](item) is object v&&(Convert.ToString(v)??"").Contains(term,StringComparison.CurrentCultureIgnoreCase)))return false;
            return true;
        }
        source.ApplyQuery(Predicate,RTGridQuery.Compare(selectors,sorts));
        nested=groupColumns.Count==0?null:new RTNestedGridSource(source,groupColumns,groupColumns[0],summaries.Select(x=>new RTGroupSummary(x.Key,x.Value)));
        grid.SetSource((IRTGridSource?)nested??source,columns);
        RTGridLayout.Restore(grid,layout);
        foreach(var c in grid.Columns.Cast<DataGridViewColumn>()){var s=sorts.FirstOrDefault(x=>x.Column==c.Name);c.HeaderCell.SortGlyphDirection=s is null?SortOrder.None:s.Descending?SortOrder.Descending:SortOrder.Ascending;}
        UpdateFooter();
    }
    private void FormatCell(object? sender,DataGridViewCellFormattingEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0||e.RowIndex>=grid.RowCount)return;
        if(nested is not null&&nested.IsGroupRow(e.RowIndex)){e.CellStyle.BackColor=RTThemeManager.Profile.Palette.SurfaceAlt;e.CellStyle.ForeColor=RTThemeManager.Current.Text;return;}
        string key=grid.Columns[e.ColumnIndex].Name;object? value=((IRTGridSource?)nested??source)?.GetValue(e.RowIndex,key);
        foreach(var rule in rules)if(rule.Column==key&&rule.Predicate(value)){e.CellStyle.ForeColor=rule.ForeColor;e.CellStyle.BackColor=rule.BackColor;break;}
    }
    private void UpdateFooter()
    {if(source is null)return;footer.Text=source.RowCount.ToString("N0")+" rows   |   "+string.Join("   |   ",summaries.Select(s=>$"{s.Key} {s.Value}: {source.Summarize(s.Key,s.Value)}"));}
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void CalendarChanged(object? s,EventArgs e)=>UpdateFooter();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=bar.BackColor=footer.BackColor=t.Surface;ForeColor=footer.ForeColor=t.Text;search.BackColor=t.Surface;search.ForeColor=t.Text;}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;RTCalendar.Changed-=CalendarChanged;}base.Dispose(disposing);}
}