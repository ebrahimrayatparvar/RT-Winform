using System.ComponentModel;
using System.Text.Json;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTConditionalRule(string Column,Func<object?,bool> Predicate,Color ForeColor,Color BackColor);
public sealed class RTGridView<T>:UserControl
{
    private readonly RTGridControl grid=new(){Dock=DockStyle.Fill};
    private readonly FlowLayoutPanel bar=new(){Dock=DockStyle.Top,Height=40,AutoScroll=true,WrapContents=false};
    private readonly Label footer=new(){Dock=DockStyle.Bottom,Height=28,TextAlign=ContentAlignment.MiddleLeft};
    private readonly FlowLayoutPanel autoFilterBar=new(){Dock=DockStyle.Top,Height=34,AutoScroll=true,WrapContents=false,Visible=false,Padding=new Padding(2)};
    private readonly Dictionary<string,TextBox> autoFilterInputs=new(StringComparer.Ordinal);
    private readonly TextBox search=new(){Width=180,PlaceholderText="Search..."};
    private readonly Dictionary<string,RTFilter> filters=new(StringComparer.Ordinal);
    private readonly Dictionary<string,RTFilter> autoFilters=new(StringComparer.Ordinal);
    private readonly Dictionary<string,HashSet<object?>> distinctFilters=new(StringComparer.Ordinal);
    private readonly List<RTSort> sorts=new();
    private readonly List<RTConditionalRule> rules=new();
    private readonly Dictionary<string,RTSummaryKind> summaries=new();
    private readonly List<RTGroupDescriptor> groupDescriptors=new();
    private RTMemoryGridSource<T>? source;
    private IReadOnlyDictionary<string,Func<T,object?>>? selectors;
    private RTGridColumn[] columns=Array.Empty<RTGridColumn>();
    private RTNestedGridSource? nested;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTGridControl Grid=>grid;
    [DefaultValue("")]public string SearchText{get=>search.Text;set=>search.Text=value??"";}
    [DefaultValue(false)]public bool ShowAutoFilterRow{get=>autoFilterBar.Visible;set{autoFilterBar.Visible=value;if(value&&autoFilterInputs.Count==0)BuildAutoFilterRow();}}
    public event EventHandler<string>? AutoFilterError;
    public RTGridView()
    {
        Controls.Add(grid);Controls.Add(footer);Controls.Add(autoFilterBar);Controls.Add(bar);
        bar.Controls.Add(search);search.TextChanged+=(_,_)=>RefreshView();
        AddButton("Columns",()=>grid.ShowColumnManager(this));
        AddButton("Clear filters",()=>{filters.Clear();autoFilters.Clear();distinctFilters.Clear();search.Clear();foreach(var input in autoFilterInputs.Values)input.Clear();RefreshView();});
        AddButton("Ungroup",()=>{groupDescriptors.Clear();RefreshView();});
        grid.ColumnHeaderMouseClick+=HeaderClick;
        grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&nested is not null&&nested.IsGroupRow(e.RowIndex)){nested.Toggle(e.RowIndex);grid.RefreshRows();}};
        grid.CellFormatting+=FormatCell;
        RTThemeManager.Changed+=ThemeChanged;RTCalendar.Changed+=CalendarChanged;ApplyTheme();
    }
    private void AddButton(string text,Action action){var b=new Button{Text=text,AutoSize=true};b.Click+=(_,_)=>action();bar.Controls.Add(b);}
    public void Bind(IReadOnlyList<T> rows,IReadOnlyDictionary<string,Func<T,object?>> accessors,IEnumerable<RTGridColumn> definitions)
    {
        columns=definitions.ToArray();selectors=accessors;source=new RTMemoryGridSource<T>(rows,accessors);
        filters.Clear();autoFilters.Clear();distinctFilters.Clear();sorts.Clear();summaries.Clear();rules.Clear();groupDescriptors.Clear();nested=null;search.Clear();
        grid.SetSource(source,columns);BuildAutoFilterRow();UpdateFooter();
    }
    public void SetFilter(RTFilter filter){EnsureColumn(filter.Column);filters[filter.Column]=filter;RefreshView();}
    public void SetSorts(IEnumerable<RTSort> values){var list=values.ToArray();foreach(var s in list)EnsureColumn(s.Column);sorts.Clear();sorts.AddRange(list);RefreshView();}
    public void SetGroup(string? column)=>SetGroups(column is null?Array.Empty<string>():new[]{column});
    public void SetGroups(IEnumerable<string> values)=>SetGroupDescriptors(values.Select(x=>new RTGroupDescriptor(x)));
    public void SetGroupDescriptors(IEnumerable<RTGroupDescriptor> values)
    {
        var list=values.ToArray();if(list.Select(x=>x.Column).Distinct(StringComparer.Ordinal).Count()!=list.Length)throw new ArgumentException("Grouping columns must be distinct.",nameof(values));
        foreach(var descriptor in list)
        {
            EnsureColumn(descriptor.Column);var type=Nullable.GetUnderlyingType(columns.Single(c=>c.Key==descriptor.Column).ValueType)??columns.Single(c=>c.Key==descriptor.Column).ValueType;
            if(descriptor.Interval is RTGroupInterval.Date or RTGroupInterval.Year or RTGroupInterval.YearMonth&&type!=typeof(DateTime)&&type!=typeof(DateOnly))throw new ArgumentException("Date intervals require a date column.",nameof(values));
            if(descriptor.Interval==RTGroupInterval.NumericRange&&!IsNumericType(type))throw new ArgumentException("NumericRange requires a numeric column.",nameof(values));
            if(descriptor.Interval==RTGroupInterval.NumericRange&&descriptor.NumericRangeSize<=0)throw new ArgumentException("NumericRange size must be positive.",nameof(values));
        }
        groupDescriptors.Clear();groupDescriptors.AddRange(list);RefreshView();
    }
    private static bool IsNumericType(Type type)=>type==typeof(byte)||type==typeof(sbyte)||type==typeof(short)||type==typeof(ushort)||type==typeof(int)||type==typeof(uint)||type==typeof(long)||type==typeof(ulong)||type==typeof(float)||type==typeof(double)||type==typeof(decimal);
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
        Command(groupDescriptors.Any(x=>x.Column==key)?"Remove from grouping":"Add to grouping",()=>{int i=groupDescriptors.FindIndex(x=>x.Column==key);if(i>=0)groupDescriptors.RemoveAt(i);else groupDescriptors.Add(new RTGroupDescriptor(key));RefreshView();});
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
        var typed=RTGridQuery.Compile(selectors,filters.Values.Concat(autoFilters.Values));string term=search.Text.Trim();
        bool Predicate(T item)
        {
            if(!typed(item))return false;
            foreach(var pair in distinctFilters){var value=selectors[pair.Key](item);if(!pair.Value.Contains(value))return false;}
            if(term.Length>0&&!columns.Any(c=>selectors[c.Key](item) is object v&&(Convert.ToString(v)??"").Contains(term,StringComparison.CurrentCultureIgnoreCase)))return false;
            return true;
        }
        source.ApplyQuery(Predicate,RTGridQuery.Compare(selectors,sorts));
        nested=groupDescriptors.Count==0?null:new RTNestedGridSource(source,groupDescriptors,groupDescriptors[0].Column,summaries.Select(x=>new RTGroupSummary(x.Key,x.Value)));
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
    private void BuildAutoFilterRow()
    {
        autoFilterBar.SuspendLayout();
        try
        {
            while(autoFilterBar.Controls.Count>0)autoFilterBar.Controls[0].Dispose();
            autoFilterInputs.Clear();
            foreach(var column in columns)
            {
                var input=new TextBox{Width=Math.Clamp(column.Width,70,260),PlaceholderText=column.Caption,Tag=column.Key,BorderStyle=BorderStyle.FixedSingle,Margin=new Padding(2)};
                input.TextChanged+=AutoFilterTextChanged;autoFilterInputs[column.Key]=input;autoFilterBar.Controls.Add(input);
            }
        }
        finally{autoFilterBar.ResumeLayout();}
        ApplyTheme();
    }
    private void AutoFilterTextChanged(object? sender,EventArgs e)
    {
        if(sender is not TextBox input||input.Tag is not string key)return;
        var definition=columns.FirstOrDefault(c=>c.Key==key);if(definition is null)return;
        if(RTGridAutoFilterParser.TryParse(key,definition.ValueType,input.Text,out var filter,out var error))
        {
            input.BackColor=RTThemeManager.Current.Surface;
            if(filter is null)autoFilters.Remove(key);else autoFilters[key]=filter;
            RefreshView();
        }
        else
        {
            input.BackColor=Color.MistyRose;AutoFilterError?.Invoke(this,error??"Invalid filter.");
        }
    }
    public string CaptureState()
    {
        var state=new RTGridViewState(
            RTGridLayout.Capture(grid),search.Text,
            filters.Values.Select(f=>new RTGridFilterState(f.Column,f.Operator,RTGridViewStateCodec.EncodeValue(f.Value))).ToArray(),
            autoFilters.Values.Select(f=>new RTGridFilterState(f.Column,f.Operator,RTGridViewStateCodec.EncodeValue(f.Value))).ToArray(),
            distinctFilters.Select(p=>new RTGridDistinctState(p.Key,p.Value.Select(RTGridViewStateCodec.EncodeValue).Where(x=>x is not null).Cast<string>().ToArray())).ToArray(),
            sorts.ToArray(),groupDescriptors.Select(x=>x.Column).ToArray(),groupDescriptors.Select(x=>new RTGridGroupState(x.Column,x.Interval,x.NumericRangeSize,x.Caption)).ToArray());
        return RTGridViewStateCodec.Serialize(state);
    }
    public void RestoreState(string json)
    {
        if(source is null||selectors is null)throw new InvalidOperationException("Bind the view before restoring state.");
        var state=RTGridViewStateCodec.Deserialize(json);
        filters.Clear();autoFilters.Clear();distinctFilters.Clear();sorts.Clear();groupDescriptors.Clear();
        foreach(var item in state.Filters)
        {
            var c=columns.FirstOrDefault(x=>x.Key==item.Column);if(c is null)continue;
            if(RTGridViewStateCodec.TryDecodeValue(item.Value,c.ValueType,out var value))filters[item.Column]=new(item.Column,item.Operator,value);
        }
        foreach(var item in state.AutoFilters)
        {
            var c=columns.FirstOrDefault(x=>x.Key==item.Column);if(c is null)continue;
            if(RTGridViewStateCodec.TryDecodeValue(item.Value,c.ValueType,out var value))autoFilters[item.Column]=new(item.Column,item.Operator,value);
        }
        foreach(var item in state.DistinctFilters)
        {
            var c=columns.FirstOrDefault(x=>x.Key==item.Column);if(c is null)continue;
            var set=new HashSet<object?>();
            foreach(var encoded in item.Values)if(RTGridViewStateCodec.TryDecodeValue(encoded,c.ValueType,out var value))set.Add(value);
            if(set.Count>0)distinctFilters[item.Column]=set;
        }
        sorts.AddRange(state.Sorts.Where(x=>columns.Any(c=>c.Key==x.Column)));
        if(state.GroupDescriptors is {Count:>0})groupDescriptors.AddRange(state.GroupDescriptors.Where(x=>columns.Any(c=>c.Key==x.Column)).Select(x=>new RTGroupDescriptor(x.Column,x.Interval,x.NumericRangeSize,x.Caption)));
        else groupDescriptors.AddRange(state.Groups.Where(x=>columns.Any(c=>c.Key==x)).Select(x=>new RTGroupDescriptor(x)));
        search.Text=state.SearchText??string.Empty;
        foreach(var pair in autoFilterInputs)
        {
            if(autoFilters.TryGetValue(pair.Key,out var f))pair.Value.Text=FormatFilterForEditor(f);else pair.Value.Clear();
        }
        RefreshView();RTGridLayout.Restore(grid,state.Layout);
    }
    private static string FormatFilterForEditor(RTFilter filter)
    {
        string prefix=filter.Operator switch{RTFilterOperator.Greater=>">",RTFilterOperator.GreaterOrEqual=>">=",RTFilterOperator.Less=>"<",RTFilterOperator.LessOrEqual=>"<=",RTFilterOperator.NotEquals=>"!=",RTFilterOperator.Equals=>"=",RTFilterOperator.IsNull=>"null",RTFilterOperator.IsNotNull=>"!null",_=>string.Empty};
        if(filter.Operator is RTFilterOperator.IsNull or RTFilterOperator.IsNotNull)return prefix;
        string value=filter.Value switch{DateTime d=>RT.WinForms.Core.RTCalendar.Format(d),DateOnly d=>RT.WinForms.Core.RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),_=>Convert.ToString(filter.Value,System.Globalization.CultureInfo.CurrentCulture)??string.Empty};
        return filter.Operator==RTFilterOperator.Contains?value:prefix+value;
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void CalendarChanged(object? s,EventArgs e){if(groupDescriptors.Any(x=>x.Interval is RTGroupInterval.Year or RTGroupInterval.YearMonth or RTGroupInterval.Date))RefreshView();else UpdateFooter();}
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=bar.BackColor=footer.BackColor=autoFilterBar.BackColor=t.Surface;ForeColor=footer.ForeColor=t.Text;search.BackColor=t.Surface;search.ForeColor=t.Text;foreach(var input in autoFilterInputs.Values){if(input.BackColor!=Color.MistyRose)input.BackColor=t.Surface;input.ForeColor=t.Text;}}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;RTCalendar.Changed-=CalendarChanged;}base.Dispose(disposing);}
}