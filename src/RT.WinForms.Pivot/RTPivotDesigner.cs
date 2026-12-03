using System.ComponentModel;
using System.Text.Json;
using System.Globalization;
using RT.WinForms.Controls;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;

public sealed record RTPivotField<T>(string Key,string Caption,Type ValueType,Func<T,object?> Selector);
public sealed record RTPivotFilterState(string Field,RTFilterOperator Operator,string? Value);
public sealed record RTPivotDesignerState(string[] RowFields,string[] ColumnFields,string[] ValueFields,RTPivotAggregate Aggregate,bool IncludeTotals,RTPivotFilterState[]? Filters=null);

public class RTPivotDesigner<T>:UserControl
{
    private readonly RTPivotGrid pivot=new(){Dock=DockStyle.Fill};
    private readonly CheckedListBox rowFields=new(){Width=190,Height=92,CheckOnClick=true,DisplayMember="Caption"};
    private readonly CheckedListBox columnFields=new(){Width=190,Height=92,CheckOnClick=true,DisplayMember="Caption"};
    private readonly CheckedListBox valueFields=new(){Width=210,Height=92,CheckOnClick=true,DisplayMember="Caption"};
    private readonly RTComboBox aggregate=new(){Width=115,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTPivotAggregate>()};
    private readonly RTCheckBox totals=new(){Checked=true,AutoSize=true};
    private readonly RTButton apply=new(){Width=90};
    private readonly RTButton swap=new(){Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton filter=new(){Width=95,VisualStyle=RTButtonStyle.Outline};
    private readonly RTLabel status=new(){AutoSize=true,Margin=new Padding(8,10,2,0)};
    private readonly Label rowsCaption=Caption("");
    private readonly Label columnsCaption=Caption("");
    private readonly Label valuesCaption=Caption("");
    private readonly Label aggregateCaption=Caption("");
    private IReadOnlyList<T> rows=Array.Empty<T>();
    private RTPivotField<T>[] fields=Array.Empty<RTPivotField<T>>();
    private RTPivotCalculatedValue[] calculated=Array.Empty<RTPivotCalculatedValue>();
    private RTFilter[] filters=Array.Empty<RTFilter>();
    private int filteredRowCount;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTPivotGrid Pivot=>pivot;
    [DefaultValue(true)]public bool IncludeTotals{get=>totals.Checked;set=>totals.Checked=value;}
    [Browsable(false)]public IReadOnlyList<RTFilter> Filters=>filters;
    [Browsable(false)]public int FilteredRowCount=>filteredRowCount;
    public event EventHandler? LayoutChanged;
    public event EventHandler? FiltersChanged;

    public RTPivotDesigner()
    {
        var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=126,Padding=new Padding(8),AutoScroll=true,WrapContents=false};
        top.Controls.AddRange(new Control[]{
            rowsCaption,rowFields,
            columnsCaption,columnFields,
            valuesCaption,valueFields,
            aggregateCaption,aggregate,totals,apply,swap,filter,status});
        Controls.Add(pivot);Controls.Add(top);
        apply.Click+=(_,_)=>Rebuild();
        swap.Click+=(_,_)=>SwapAxes();
        filter.Click+=(_,_)=>EditFilters();
        rowFields.ItemCheck+=DeferredRebuild;
        columnFields.ItemCheck+=DeferredRebuild;
        valueFields.ItemCheck+=DeferredRebuild;
        aggregate.SelectedIndexChanged+=(_,_)=>Rebuild();
        totals.CheckedChanged+=(_,_)=>Rebuild();
        RTSettings.Changed+=SettingsChanged;UpdateText();
    }
    private void SettingsChanged(object? sender,EventArgs e)=>UpdateText();
    private void UpdateText()
    {
        totals.Text=RTLocalization.Text("Pivot.Totals","Totals");apply.Text=RTLocalization.Text("Common.Apply","Apply");
        swap.Text=RTLocalization.Text("Pivot.SwapAxes","Swap axes");
        filter.Text=filters.Length==0?RTLocalization.Text("Pivot.Filters","Filters"):RTLocalization.Text("Pivot.Filters","Filters")+" ("+filters.Length.ToString(CultureInfo.CurrentCulture)+")";
        rowsCaption.Text=RTLocalization.Text("Pivot.Rows","Rows");columnsCaption.Text=RTLocalization.Text("Pivot.Columns","Columns");
        valuesCaption.Text=RTLocalization.Text("Pivot.Values","Values");aggregateCaption.Text=RTLocalization.Text("Pivot.Aggregate","Aggregate");
    }
    private static Label Caption(string text)=>new(){Text=text,AutoSize=true,Margin=new Padding(8,10,2,0)};
    private void DeferredRebuild(object? s,ItemCheckEventArgs e){if(IsHandleCreated)BeginInvoke((Action)Rebuild);}

    public void Bind(IReadOnlyList<T> data,IEnumerable<RTPivotField<T>> definitions)
    {
        rows=data??throw new ArgumentNullException(nameof(data));fields=definitions.ToArray();filters=Array.Empty<RTFilter>();
        if(fields.Length<3||fields.Any(f=>string.IsNullOrWhiteSpace(f.Key))||fields.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=fields.Length)
            throw new ArgumentException("At least three uniquely keyed fields are required.",nameof(definitions));
        var dimensions=fields.Where(f=>!IsNumeric(f.ValueType)).ToArray();
        var values=fields.Where(f=>IsNumeric(f.ValueType)).ToArray();
        if(dimensions.Length<2||values.Length==0)throw new ArgumentException("Two dimension fields and one numeric measure are required.",nameof(definitions));
        Fill(rowFields,dimensions);Fill(columnFields,dimensions);Fill(valueFields,values);
        if(rowFields.Items.Count>0)rowFields.SetItemChecked(0,true);
        if(columnFields.Items.Count>1)columnFields.SetItemChecked(1,true);else if(columnFields.Items.Count>0)columnFields.SetItemChecked(0,true);
        if(valueFields.Items.Count>0)valueFields.SetItemChecked(0,true);
        Rebuild();
    }
    public void SetCalculatedValues(IEnumerable<RTPivotCalculatedValue>? values){calculated=values?.ToArray()??Array.Empty<RTPivotCalculatedValue>();Rebuild();}
    public void SetFilters(IEnumerable<RTFilter>? value)
    {
        var next=value?.ToArray()??Array.Empty<RTFilter>();ValidateFilters(next);filters=next;Rebuild();FiltersChanged?.Invoke(this,EventArgs.Empty);
    }
    public void ClearFilters()=>SetFilters(null);
    private void EditFilters()
    {
        if(fields.Length==0)return;
        if(!RTPivotFilterDialog.Show(this,fields,filters,out var next))return;SetFilters(next);
    }
    private void ValidateFilters(IEnumerable<RTFilter> value)
    {
        foreach(var item in value)
        {
            var field=fields.FirstOrDefault(x=>x.Key.Equals(item.Column,StringComparison.Ordinal))??throw new ArgumentException("Unknown pivot filter field: "+item.Column);
            if(item.Operator is RTFilterOperator.IsNull or RTFilterOperator.IsNotNull)continue;
            if(item.Value is null)throw new ArgumentException("Filter value is required.");
            var target=Nullable.GetUnderlyingType(field.ValueType)??field.ValueType;if(!target.IsAssignableFrom(item.Value.GetType()))throw new ArgumentException("Pivot filter value type does not match field "+field.Key+".");
        }
    }
    public string CaptureLayout()
    {
        var state=new RTPivotDesignerState(Keys(rowFields),Keys(columnFields),Keys(valueFields),aggregate.SelectedItem is RTPivotAggregate a?a:RTPivotAggregate.Sum,IncludeTotals,
            filters.Select(f=>new RTPivotFilterState(f.Column,f.Operator,FormatFilterValue(f.Value))).ToArray());
        return JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true});
    }
    public void RestoreLayout(string json)
    {
        var state=JsonSerializer.Deserialize<RTPivotDesignerState>(json)??throw new ArgumentException("Invalid pivot layout.",nameof(json));
        SetChecked(rowFields,state.RowFields);SetChecked(columnFields,state.ColumnFields);SetChecked(valueFields,state.ValueFields);
        aggregate.SelectedItem=state.Aggregate;totals.Checked=state.IncludeTotals;
        filters=(state.Filters??Array.Empty<RTPivotFilterState>()).Select(ParseFilterState).Where(x=>x is not null).Cast<RTFilter>().ToArray();Rebuild();
    }
    private static string? FormatFilterValue(object? value)=>value switch
    {
        null=>null,
        DateTime d=>d.ToString("O",CultureInfo.InvariantCulture),
        DateOnly d=>d.ToString("O",CultureInfo.InvariantCulture),
        TimeOnly t=>t.ToString("O",CultureInfo.InvariantCulture),
        IFormattable f=>f.ToString(null,CultureInfo.InvariantCulture),
        _=>Convert.ToString(value,CultureInfo.InvariantCulture)
    };
    private RTFilter? ParseFilterState(RTPivotFilterState state)
    {
        var field=fields.FirstOrDefault(x=>x.Key.Equals(state.Field,StringComparison.Ordinal));if(field is null)return null;
        if(state.Operator is RTFilterOperator.IsNull or RTFilterOperator.IsNotNull)return new RTFilter(state.Field,state.Operator,null);
        object? value=null;Type type=Nullable.GetUnderlyingType(field.ValueType)??field.ValueType;
        if(type==typeof(DateTime)&&DateTime.TryParse(state.Value,CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var dt))value=dt;
        else if(type==typeof(DateOnly)&&DateOnly.TryParse(state.Value,CultureInfo.InvariantCulture,DateTimeStyles.None,out var date))value=date;
        else if(type==typeof(TimeOnly)&&TimeOnly.TryParse(state.Value,CultureInfo.InvariantCulture,DateTimeStyles.None,out var time))value=time;
        else if(state.Value is not null&&RTGridQuery.TryParseValue(state.Value,type,out var parsed))value=parsed;
        return value is null?null:new RTFilter(state.Field,state.Operator,value);
    }

    private void SwapAxes()
    {
        var rows=Keys(rowFields);var cols=Keys(columnFields);SetChecked(rowFields,cols);SetChecked(columnFields,rows);Rebuild();
    }
    private static void Fill(CheckedListBox list,IEnumerable<RTPivotField<T>> values){list.Items.Clear();foreach(var value in values)list.Items.Add(value);}
    private static string[] Keys(CheckedListBox list)=>list.CheckedItems.Cast<RTPivotField<T>>().Select(x=>x.Key).ToArray();
    private void SetChecked(CheckedListBox list,IEnumerable<string> keys)
    {
        var selected=keys.ToHashSet(StringComparer.Ordinal);
        for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,list.Items[i] is RTPivotField<T> f&&selected.Contains(f.Key));
    }
    private void Rebuild()
    {
        if(fields.Length==0)return;
        var rd=rowFields.CheckedItems.Cast<RTPivotField<T>>().ToArray();
        var cd=columnFields.CheckedItems.Cast<RTPivotField<T>>().ToArray();
        var vf=valueFields.CheckedItems.Cast<RTPivotField<T>>().ToArray();
        if(rd.Length==0||cd.Length==0||vf.Length==0){status.Text="Choose row, column and value fields";return;}
        if(rd.Select(x=>x.Key).Intersect(cd.Select(x=>x.Key),StringComparer.Ordinal).Any()){status.Text="Row and column fields must be different";return;}
        var agg=aggregate.SelectedItem is RTPivotAggregate a?a:RTPivotAggregate.Sum;
        var rowDimensions=rd.Select(f=>new RTPivotDimension<T>(f.Key,f.Caption,f.Selector)).ToArray();
        var columnDimensions=cd.Select(f=>new RTPivotDimension<T>(f.Key,f.Caption,f.Selector)).ToArray();
        var values=vf.Select(f=>new RTPivotValue<T>(f.Key,f.Caption,x=>Convert.ToDecimal(f.Selector(x),System.Globalization.CultureInfo.InvariantCulture),agg)).ToArray();
        var selectedRows=filters.Length==0?rows:rows.Where(item=>filters.All(filter=>RTGridQuery.Matches(fields.First(x=>x.Key==filter.Column).Selector(item),filter))).ToArray();
        filteredRowCount=selectedRows.Count;
        RTPivotMatrix.Bind(pivot,selectedRows,rowDimensions,columnDimensions,values,calculated,IncludeTotals);
        filter.Text=filters.Length==0?RTLocalization.Text("Pivot.Filters","Filters"):RTLocalization.Text("Pivot.Filters","Filters")+" ("+filters.Length.ToString(CultureInfo.CurrentCulture)+")";
        status.Text=$"{rd.Length}R × {cd.Length}C × {vf.Length}V · {filteredRowCount:N0}/{rows.Count:N0}";LayoutChanged?.Invoke(this,EventArgs.Empty);
    }
    private static bool IsNumeric(Type type){type=Nullable.GetUnderlyingType(type)??type;return type==typeof(byte)||type==typeof(sbyte)||type==typeof(short)||type==typeof(ushort)||type==typeof(int)||type==typeof(uint)||type==typeof(long)||type==typeof(ulong)||type==typeof(float)||type==typeof(double)||type==typeof(decimal);}
    protected override void Dispose(bool disposing){if(disposing)RTSettings.Changed-=SettingsChanged;base.Dispose(disposing);}
}
