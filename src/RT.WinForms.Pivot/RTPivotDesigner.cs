using System.ComponentModel;
using System.Text.Json;
using RT.WinForms.Controls;
namespace RT.WinForms.Pivot;

public sealed record RTPivotField<T>(string Key,string Caption,Type ValueType,Func<T,object?> Selector);
public sealed record RTPivotDesignerState(string[] RowFields,string[] ColumnFields,string[] ValueFields,RTPivotAggregate Aggregate,bool IncludeTotals);

public class RTPivotDesigner<T>:UserControl
{
    private readonly RTPivotGrid pivot=new(){Dock=DockStyle.Fill};
    private readonly CheckedListBox rowFields=new(){Width=190,Height=92,CheckOnClick=true,DisplayMember="Caption"};
    private readonly CheckedListBox columnFields=new(){Width=190,Height=92,CheckOnClick=true,DisplayMember="Caption"};
    private readonly CheckedListBox valueFields=new(){Width=210,Height=92,CheckOnClick=true,DisplayMember="Caption"};
    private readonly RTComboBox aggregate=new(){Width=115,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTPivotAggregate>()};
    private readonly RTCheckBox totals=new(){Text="Totals",Checked=true,AutoSize=true};
    private readonly RTButton apply=new(){Text="Apply",Width=90};
    private readonly RTButton swap=new(){Text="Swap axes",Width=105,VisualStyle=RTButtonStyle.Outline};
    private readonly RTLabel status=new(){AutoSize=true,Margin=new Padding(8,10,2,0)};
    private IReadOnlyList<T> rows=Array.Empty<T>();
    private RTPivotField<T>[] fields=Array.Empty<RTPivotField<T>>();
    private RTPivotCalculatedValue[] calculated=Array.Empty<RTPivotCalculatedValue>();

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTPivotGrid Pivot=>pivot;
    [DefaultValue(true)]public bool IncludeTotals{get=>totals.Checked;set=>totals.Checked=value;}
    public event EventHandler? LayoutChanged;

    public RTPivotDesigner()
    {
        var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=126,Padding=new Padding(8),AutoScroll=true,WrapContents=false};
        top.Controls.AddRange(new Control[]{
            Caption("Rows"),rowFields,
            Caption("Columns"),columnFields,
            Caption("Values"),valueFields,
            Caption("Aggregate"),aggregate,totals,apply,swap,status});
        Controls.Add(pivot);Controls.Add(top);
        apply.Click+=(_,_)=>Rebuild();
        swap.Click+=(_,_)=>SwapAxes();
        rowFields.ItemCheck+=DeferredRebuild;
        columnFields.ItemCheck+=DeferredRebuild;
        valueFields.ItemCheck+=DeferredRebuild;
        aggregate.SelectedIndexChanged+=(_,_)=>Rebuild();
        totals.CheckedChanged+=(_,_)=>Rebuild();
    }
    private static Label Caption(string text)=>new(){Text=text,AutoSize=true,Margin=new Padding(8,10,2,0)};
    private void DeferredRebuild(object? s,ItemCheckEventArgs e){if(IsHandleCreated)BeginInvoke((Action)Rebuild);}

    public void Bind(IReadOnlyList<T> data,IEnumerable<RTPivotField<T>> definitions)
    {
        rows=data??throw new ArgumentNullException(nameof(data));fields=definitions.ToArray();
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
    public string CaptureLayout()
    {
        var state=new RTPivotDesignerState(Keys(rowFields),Keys(columnFields),Keys(valueFields),aggregate.SelectedItem is RTPivotAggregate a?a:RTPivotAggregate.Sum,IncludeTotals);
        return JsonSerializer.Serialize(state,new JsonSerializerOptions{WriteIndented=true});
    }
    public void RestoreLayout(string json)
    {
        var state=JsonSerializer.Deserialize<RTPivotDesignerState>(json)??throw new ArgumentException("Invalid pivot layout.",nameof(json));
        SetChecked(rowFields,state.RowFields);SetChecked(columnFields,state.ColumnFields);SetChecked(valueFields,state.ValueFields);
        aggregate.SelectedItem=state.Aggregate;totals.Checked=state.IncludeTotals;Rebuild();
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
        RTPivotMatrix.Bind(pivot,rows,rowDimensions,columnDimensions,values,calculated,IncludeTotals);
        status.Text=$"{rd.Length}R × {cd.Length}C × {vf.Length}V";LayoutChanged?.Invoke(this,EventArgs.Empty);
    }
    private static bool IsNumeric(Type type){type=Nullable.GetUnderlyingType(type)??type;return type==typeof(byte)||type==typeof(sbyte)||type==typeof(short)||type==typeof(ushort)||type==typeof(int)||type==typeof(uint)||type==typeof(long)||type==typeof(ulong)||type==typeof(float)||type==typeof(double)||type==typeof(decimal);}
}
