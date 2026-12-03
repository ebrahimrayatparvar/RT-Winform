using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public class RTEditableGridControl:RTGridControl
{
    private IRTEditableGridSource? editable;
    private readonly Dictionary<string,Type> types=new(StringComparer.Ordinal);
    public RTEditableGridControl(){CellBeginEdit+=Begin;CellValidating+=ValidateValue;CellParsing+=Parse;CellValuePushed+=Push;}
    public void BindEditable(IRTEditableGridSource source,IEnumerable<RTGridColumn> columns,IReadOnlyDictionary<string,Func<DataGridViewColumn>>? repositories=null)
    {
        var specs=columns.ToArray();editable=null;types.Clear();foreach(var c in specs)types.Add(c.Key,c.ValueType);
        SetSource(source,specs);editable=source;ReadOnly=false;SelectionMode=DataGridViewSelectionMode.CellSelect;
        if(repositories is not null)foreach(var pair in repositories){if(!types.ContainsKey(pair.Key))throw new ArgumentException("Repository editor references an unknown column.",nameof(repositories));ReplaceColumn(pair.Key,pair.Value());}
        foreach(DataGridViewColumn c in Columns)c.ReadOnly=!source.CanEdit(c.Name);
    }
    public void SetRepository(string key,Func<DataGridViewColumn> factory){ArgumentNullException.ThrowIfNull(factory);ReplaceColumn(key,factory());if(editable is not null)Columns[key]!.ReadOnly=!editable.CanEdit(key);}
    public bool UndoEdit(out string? error){if(editable is not RTTransactionalGridSource transaction){error="The source is not transactional.";return false;}bool result=transaction.Undo(out error);if(result)RefreshRows();return result;}
    public bool RedoEdit(out string? error){if(editable is not RTTransactionalGridSource transaction){error="The source is not transactional.";return false;}bool result=transaction.Redo(out error);if(result)RefreshRows();return result;}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(keyData==(Keys.Control|Keys.Z)&&editable is RTTransactionalGridSource){UndoEdit(out _);return true;}
        if(keyData==(Keys.Control|Keys.Y)&&editable is RTTransactionalGridSource){RedoEdit(out _);return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }
    private void Begin(object? s,DataGridViewCellCancelEventArgs e){if(editable is null||!editable.CanEdit(Columns[e.ColumnIndex].Name))e.Cancel=true;}
    private bool ConvertValue(object? input,string key,out object? value)
    {
        var type=types[key];var target=Nullable.GetUnderlyingType(type)??type;
        if(input is null||input==DBNull.Value){value=null;return !type.IsValueType||Nullable.GetUnderlyingType(type)!=null;}
        if(target.IsInstanceOfType(input)){value=input;return true;}
        if(target==typeof(DateTime)&&input is string text&&RTCalendar.TryParse(text,out var date)){value=date;return true;}
        if(target.IsEnum&&input is string enumText&&Enum.TryParse(target,enumText,true,out var enumValue)){value=enumValue;return true;}
        return RTGridQuery.TryParseValue(Convert.ToString(input)??"",type,out value);
    }
    private void ValidateValue(object? s,DataGridViewCellValidatingEventArgs e){if(editable is null||!IsCurrentCellInEditMode)return;var key=Columns[e.ColumnIndex].Name;if(!editable.CanEdit(key))return;if(!ConvertValue(e.FormattedValue,key,out _)){e.Cancel=true;Rows[e.RowIndex].ErrorText="Invalid value.";}else Rows[e.RowIndex].ErrorText="";}
    private void Parse(object? s,DataGridViewCellParsingEventArgs e){if(editable is null)return;var key=Columns[e.ColumnIndex].Name;if(ConvertValue(e.Value,key,out var value)){e.Value=value;e.ParsingApplied=true;}}
    private void Push(object? s,DataGridViewCellValueEventArgs e){if(editable is null)return;var key=Columns[e.ColumnIndex].Name;if(!ConvertValue(e.Value,key,out var value)){Rows[e.RowIndex].ErrorText="Invalid value.";return;}if(!editable.TrySetValue(e.RowIndex,key,value,out var error)){Rows[e.RowIndex].ErrorText=error??"Update rejected.";InvalidateCell(e.ColumnIndex,e.RowIndex);}else Rows[e.RowIndex].ErrorText="";}
}