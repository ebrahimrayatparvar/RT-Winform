using System.ComponentModel;
using RT.WinForms.Controls;
namespace RT.WinForms.Pivot;
public sealed record RTPivotField<T>(string Key,string Caption,Type ValueType,Func<T,object?> Selector);
public class RTPivotDesigner<T>:UserControl
{
    private readonly RTPivotGrid pivot=new(){Dock=DockStyle.Fill};
    private readonly RTComboBox row=new(){Width=160,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly RTComboBox column=new(){Width=160,DropDownStyle=ComboBoxStyle.DropDownList};
    private readonly CheckedListBox measures=new(){Width=220,Height=88,CheckOnClick=true,DisplayMember="Caption"};
    private readonly RTComboBox aggregate=new(){Width=120,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTPivotAggregate>()};
    private readonly RTButton apply=new(){Text="Apply",Width=90};
    private IReadOnlyList<T> rows=Array.Empty<T>();
    private RTPivotField<T>[] fields=Array.Empty<RTPivotField<T>>();
    public RTPivotGrid Pivot=>pivot;
    public RTPivotDesigner()
    {
        var top=new FlowLayoutPanel{Dock=DockStyle.Top,Height=105,Padding=new Padding(8),AutoScroll=true,WrapContents=false};
        top.Controls.AddRange(new Control[]{new Label{Text="Rows",AutoSize=true,Margin=new Padding(4,10,2,0)},row,new Label{Text="Columns",AutoSize=true,Margin=new Padding(10,10,2,0)},column,new Label{Text="Values",AutoSize=true,Margin=new Padding(10,10,2,0)},measures,aggregate,apply});
        Controls.Add(pivot);Controls.Add(top);apply.Click+=(_,_)=>Rebuild();measures.ItemCheck+=(_,_)=>BeginInvoke((Action)Rebuild);
    }
    public void Bind(IReadOnlyList<T> data,IEnumerable<RTPivotField<T>> definitions)
    {
        rows=data??throw new ArgumentNullException(nameof(data));fields=definitions.ToArray();
        if(fields.Length<3||fields.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=fields.Length)throw new ArgumentException("At least three uniquely keyed fields are required.",nameof(definitions));
        var dimensions=fields.Where(f=>f.ValueType==typeof(string)||f.ValueType.IsEnum||f.ValueType==typeof(DateTime)||f.ValueType==typeof(DateOnly)).ToArray();
        var values=fields.Where(f=>IsNumeric(f.ValueType)).ToArray();
        if(dimensions.Length<2||values.Length==0)throw new ArgumentException("Two dimension fields and one numeric measure are required.",nameof(definitions));
        row.DataSource=dimensions.ToArray();row.DisplayMember=nameof(RTPivotField<T>.Caption);
        column.DataSource=dimensions.ToArray();column.DisplayMember=nameof(RTPivotField<T>.Caption);if(column.Items.Count>1)column.SelectedIndex=1;
        measures.Items.Clear();foreach(var f in values)measures.Items.Add(f);if(measures.Items.Count>0)measures.SetItemChecked(0,true);
        Rebuild();
    }
    private void Rebuild()
    {
        if(row.SelectedItem is not RTPivotField<T> rf||column.SelectedItem is not RTPivotField<T> cf||rf.Key==cf.Key)return;
        var chosen=measures.CheckedItems.Cast<RTPivotField<T>>().ToArray();if(chosen.Length==0)return;var agg=aggregate.SelectedItem is RTPivotAggregate a?a:RTPivotAggregate.Sum;
        string Dim(object? v)=>v switch{DateTime d=>RT.WinForms.Core.RTCalendar.Format(d),DateOnly d=>RT.WinForms.Core.RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),null=>"(empty)",_=>Convert.ToString(v)??""};
        var ms=chosen.Select(f=>new RTPivotMeasure<T>(f.Key,f.Caption,x=>Convert.ToDecimal(f.Selector(x),System.Globalization.CultureInfo.InvariantCulture),agg)).ToArray();
        pivot.BindAdvanced(rows,x=>Dim(rf.Selector(x)),x=>Dim(cf.Selector(x)),ms,true);
    }
    private static bool IsNumeric(Type type){type=Nullable.GetUnderlyingType(type)??type;return type==typeof(byte)||type==typeof(sbyte)||type==typeof(short)||type==typeof(ushort)||type==typeof(int)||type==typeof(uint)||type==typeof(long)||type==typeof(ulong)||type==typeof(float)||type==typeof(double)||type==typeof(decimal);}
}
