using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTConditionalRule(string Column, Func<object?,bool> Predicate, Color ForeColor, Color BackColor);
public sealed class RTGridView<T> : UserControl
{
    private readonly RTGridControl grid=new(){Dock=DockStyle.Fill};
    private readonly FlowLayoutPanel bar=new(){Dock=DockStyle.Top,Height=40,AutoScroll=true,WrapContents=false};
    private readonly Label footer=new(){Dock=DockStyle.Bottom,Height=28,TextAlign=ContentAlignment.MiddleLeft};
    private readonly Dictionary<string,RTFilter> filters=new(StringComparer.Ordinal);
    private readonly List<RTSort> sorts=new();
    private readonly List<RTConditionalRule> rules=new();
    private readonly Dictionary<string,RTSummaryKind> summaries=new();
    private RTMemoryGridSource<T>? source;
    private IReadOnlyDictionary<string,Func<T,object?>>? selectors;
    private RTGridColumn[] columns=Array.Empty<RTGridColumn>();
    private RTGroupedGridSource? grouped;
    private string? groupColumn;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTGridControl Grid=>grid;
    public RTGridView()
    {
        Controls.Add(grid);Controls.Add(footer);Controls.Add(bar);
        AddButton("Columns",()=>grid.ShowColumnChooser(this));
        AddButton("Clear filters",()=>{filters.Clear();RefreshView();});
        AddButton("Ungroup",()=>{groupColumn=null;RefreshView();});
        grid.ColumnHeaderMouseClick+=HeaderClick;
        grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&grouped is not null&&grouped.IsGroupRow(e.RowIndex)){grouped.Toggle(e.RowIndex);grid.RefreshRows();}};
        grid.CellFormatting+=FormatCell;
        RTThemeManager.Changed+=ThemeChanged;RTCalendar.Changed+=CalendarChanged;ApplyTheme();
    }
    private void AddButton(string text,Action action){var b=new Button{Text=text,AutoSize=true};b.Click+=(_,_)=>action();bar.Controls.Add(b);}
    public void Bind(IReadOnlyList<T> rows,IReadOnlyDictionary<string,Func<T,object?>> accessors,IEnumerable<RTGridColumn> definitions)
    {
        columns=definitions.ToArray();selectors=accessors;source=new RTMemoryGridSource<T>(rows,accessors);
        filters.Clear();sorts.Clear();summaries.Clear();rules.Clear();groupColumn=null;grouped=null;
        grid.SetSource(source,columns);UpdateFooter();
    }
    public void SetFilter(RTFilter filter){EnsureColumn(filter.Column);filters[filter.Column]=filter;RefreshView();}
    public void SetSorts(IEnumerable<RTSort> values){var list=values.ToArray();foreach(var s in list)EnsureColumn(s.Column);sorts.Clear();sorts.AddRange(list);RefreshView();}
    public void SetGroup(string? column){if(column is not null){EnsureColumn(column);if(columns.Single(c=>c.Key==column).ValueType!=typeof(string))throw new ArgumentException("Grouping currently requires a string column.");}groupColumn=column;RefreshView();}
    public void SetSummary(string column,RTSummaryKind kind){EnsureColumn(column);summaries[column]=kind;UpdateFooter();}
    public void AddConditionalRule(RTConditionalRule rule){EnsureColumn(rule.Column);rules.Add(rule);grid.Invalidate();}
    private void EnsureColumn(string key){if(!columns.Any(c=>c.Key==key))throw new ArgumentException("Unknown column.",nameof(key));}
    private void HeaderClick(object? sender,DataGridViewCellMouseEventArgs e)
    {
        if(source is null||e.ColumnIndex<0)return;string key=grid.Columns[e.ColumnIndex].Name;
        if(e.Button==MouseButtons.Right)
        {
            using var menu=new ContextMenuStrip();
            menu.Items.Add("Filter...",null,(_,_)=>EditFilter(key));
            if(columns.Single(c=>c.Key==key).ValueType==typeof(string))menu.Items.Add("Group by this column",null,(_,_)=>SetGroup(key));
            menu.Items.Add("Clear filter",null,(_,_)=>{filters.Remove(key);RefreshView();});
            // Keep the menu alive until its selection is made.
            var bounds=grid.GetCellDisplayRectangle(e.ColumnIndex,-1,true);
            using var dialog=new Form{Text="Column: "+key,StartPosition=FormStartPosition.CenterParent,Width=300,Height=180,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false};
            var choices=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown};
            foreach(ToolStripItem item in menu.Items){var b=new Button{Text=item.Text,Width=240};b.Click+=(_,_)=>{dialog.Close();item.PerformClick();};choices.Controls.Add(b);}
            dialog.Controls.Add(choices);dialog.ShowDialog(this);return;
        }
        if(e.Button!=MouseButtons.Left)return;
        var old=sorts.FindIndex(s=>s.Column==key);bool descending=old>=0&&!sorts[old].Descending;
        if((ModifierKeys&Keys.Shift)==0)sorts.Clear();else if(old>=0)sorts.RemoveAt(old);
        sorts.Add(new RTSort(key,descending));RefreshView();
    }
    private void EditFilter(string key)
    {filters.TryGetValue(key,out var initial);if(!RTGridFilterDialog.TryEdit(this,columns.Single(c=>c.Key==key),initial,out var filter))return;if(filter is null)filters.Remove(key);else filters[key]=filter;RefreshView();}
    private void RefreshView()
    {
        if(source is null||selectors is null)return;
        var layout=RTGridLayout.Capture(grid);
        source.ApplyQuery(RTGridQuery.Compile(selectors,filters.Values),RTGridQuery.Compare(selectors,sorts));
        grouped=groupColumn is null?null:new RTGroupedGridSource(source,groupColumn);
        grid.SetSource((IRTGridSource?)grouped??source,columns);
        RTGridLayout.Restore(grid,layout);
        foreach(var c in grid.Columns.Cast<DataGridViewColumn>()){var s=sorts.FirstOrDefault(x=>x.Column==c.Name);c.HeaderCell.SortGlyphDirection=s is null?SortOrder.None:s.Descending?SortOrder.Descending:SortOrder.Ascending;}
        UpdateFooter();
    }
    private void FormatCell(object? sender,DataGridViewCellFormattingEventArgs e)
    {
        if(e.RowIndex<0||e.ColumnIndex<0||e.RowIndex>=grid.RowCount)return;
        if(grouped is not null&&grouped.IsGroupRow(e.RowIndex)){e.CellStyle.BackColor=RTThemeManager.Current.Border;e.CellStyle.ForeColor=RTThemeManager.Current.Text;return;}
        string key=grid.Columns[e.ColumnIndex].Name;
        object? value=( (IRTGridSource?)grouped??source)?.GetValue(e.RowIndex,key);
        foreach(var rule in rules)if(rule.Column==key&&rule.Predicate(value)){e.CellStyle.ForeColor=rule.ForeColor;e.CellStyle.BackColor=rule.BackColor;break;}
    }
    private void UpdateFooter()
    {if(source is null)return;footer.Text=source.RowCount.ToString("N0")+" rows   |   "+string.Join("   |   ",summaries.Select(s=>$"{s.Key} {s.Value}: {source.Summarize(s.Key,s.Value)}"));}
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void CalendarChanged(object? s,EventArgs e)=>UpdateFooter();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=bar.BackColor=footer.BackColor=t.Surface;ForeColor=footer.ForeColor=t.Text;}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;RTCalendar.Changed-=CalendarChanged;}base.Dispose(disposing);}
}