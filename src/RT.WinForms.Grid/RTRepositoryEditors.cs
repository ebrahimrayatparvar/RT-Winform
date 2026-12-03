namespace RT.WinForms.Grid;
public sealed record RTLookupOption(object Key,string Caption);
public static class RTRepositoryEditors
{
    // Call before rows are populated; the grid's typed source remains responsible for persistence.
    public static DataGridViewColumn Text(string key,string caption,Type type)=>new DataGridViewTextBoxColumn{Name=key,HeaderText=caption,ValueType=type,SortMode=DataGridViewColumnSortMode.Programmatic};
    public static DataGridViewColumn Check(string key,string caption,bool nullable=false)=>new DataGridViewCheckBoxColumn{Name=key,HeaderText=caption,ThreeState=nullable,ValueType=nullable?typeof(bool?):typeof(bool),SortMode=DataGridViewColumnSortMode.Programmatic};
    public static DataGridViewColumn Lookup(string key,string caption,Type type,IEnumerable<RTLookupOption> values)
    {
        var data=values.ToArray();if(data.Any(x=>x.Key is null||!type.IsInstanceOfType(x.Key))||data.Select(x=>x.Key).Distinct().Count()!=data.Length)throw new ArgumentException("Unique typed lookup keys required.");
        return new DataGridViewComboBoxColumn{Name=key,HeaderText=caption,ValueType=type,DataSource=data,ValueMember=nameof(RTLookupOption.Key),DisplayMember=nameof(RTLookupOption.Caption),DisplayStyle=DataGridViewComboBoxDisplayStyle.DropDownButton,SortMode=DataGridViewColumnSortMode.Programmatic};
    }
}