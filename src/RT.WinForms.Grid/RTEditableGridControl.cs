using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public class RTEditableGridControl:RTGridControl
{
    private IRTEditableGridSource? editable;
    private readonly Dictionary<string,Type> types=new(StringComparer.Ordinal);
    public RTEditableGridControl(){CellBeginEdit+=Begin;CellValidating+=ValidateValue;CellParsing+=Parse;CellValuePushed+=Push;}
    public void BindEditable(IRTEditableGridSource source,IEnumerable<RTGridColumn> columns)
    {
        var specs=columns.ToArray();editable=null;types.Clear();foreach(var c in specs)types.Add(c.Key,c.ValueType);
        SetSource(source,specs);editable=source;ReadOnly=false;SelectionMode=DataGridViewSelectionMode.CellSelect;
        foreach(DataGridViewColumn c in Columns)c.ReadOnly=!source.CanEdit(c.Name);
    }
    private void Begin(object? s,DataGridViewCellCancelEventArgs e){if(editable is null||!editable.CanEdit(Columns[e.ColumnIndex].Name))e.Cancel=true;}
    private bool ConvertValue(object? input,string key,out object? value)
    {var type=types[key];if(input is null){value=null;return !type.IsValueType||Nullable.GetUnderlyingType(type)!=null;}if(type.IsInstanceOfType(input)){value=input;return true;}return RTGridQuery.TryParseValue(Convert.ToString(input)??"",type,out value);}
    private void ValidateValue(object? s,DataGridViewCellValidatingEventArgs e){if(editable is null||!IsCurrentCellInEditMode)return;var key=Columns[e.ColumnIndex].Name;if(!editable.CanEdit(key))return;if(!ConvertValue(e.FormattedValue,key,out _)){e.Cancel=true;Rows[e.RowIndex].ErrorText="Invalid value.";}else Rows[e.RowIndex].ErrorText="";}
    private void Parse(object? s,DataGridViewCellParsingEventArgs e){if(editable is null)return;var key=Columns[e.ColumnIndex].Name;if(ConvertValue(e.Value,key,out var value)){e.Value=value;e.ParsingApplied=true;}}
    private void Push(object? s,DataGridViewCellValueEventArgs e){if(editable is null)return;var key=Columns[e.ColumnIndex].Name;if(!ConvertValue(e.Value,key,out var value)){Rows[e.RowIndex].ErrorText="Invalid value.";return;}if(!editable.TrySetValue(e.RowIndex,key,value,out var error)){Rows[e.RowIndex].ErrorText=error??"Update rejected.";InvalidateCell(e.ColumnIndex,e.RowIndex);}else Rows[e.RowIndex].ErrorText="";}
}