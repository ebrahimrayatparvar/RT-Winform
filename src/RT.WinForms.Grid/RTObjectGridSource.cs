using System.ComponentModel;

namespace RT.WinForms.Grid;

[AttributeUsage(AttributeTargets.Property,AllowMultiple=false,Inherited=true)]
public sealed class RTGridFieldAttribute:Attribute
{
    public string? Caption{get;set;}
    public int Order{get;set;}=int.MaxValue;
    public int Width{get;set;}=120;
    public bool Visible{get;set;}=true;
    public string? Format{get;set;}
}

public sealed record RTObjectGridField(
    string Key,
    string Caption,
    Type ValueType,
    int Width,
    int Order,
    bool Visible,
    string? Format,
    PropertyDescriptor Property);

public sealed class RTObjectGridSchema<T>
{
    public IReadOnlyList<RTObjectGridField> Fields{get;}
    public IReadOnlyDictionary<string,Func<T,object?>> Selectors{get;}
    public RTGridColumn[] Columns=>Fields.Select(f=>new RTGridColumn(f.Key,f.Caption,f.ValueType,f.Width)).ToArray();

    private RTObjectGridSchema(IReadOnlyList<RTObjectGridField> fields)
    {
        Fields=fields;
        Selectors=fields.ToDictionary(f=>f.Key,f=>(Func<T,object?>)(row=>f.Property.GetValue(row)),StringComparer.Ordinal);
    }

    public static RTObjectGridSchema<T> Create(IEnumerable<string>? include=null,IEnumerable<string>? exclude=null)
    {
        var includeSet=include?.ToHashSet(StringComparer.Ordinal);
        var excludeSet=exclude?.ToHashSet(StringComparer.Ordinal)??new HashSet<string>(StringComparer.Ordinal);
        int sequence=0;
        var fields=new List<(RTObjectGridField Field,int Sequence)>();
        foreach(PropertyDescriptor property in TypeDescriptor.GetProperties(typeof(T)).Cast<PropertyDescriptor>())
        {
            if(!property.IsBrowsable||excludeSet.Contains(property.Name)||(includeSet is not null&&!includeSet.Contains(property.Name)))continue;
            var attr=property.Attributes[typeof(RTGridFieldAttribute)] as RTGridFieldAttribute;
            int width=Math.Clamp(attr?.Width??120,24,2000);
            string caption=attr?.Caption??property.DisplayName??property.Name;
            fields.Add((new RTObjectGridField(property.Name,caption,property.PropertyType,width,attr?.Order??int.MaxValue,attr?.Visible??true,attr?.Format,property),sequence++));
        }
        var ordered=fields.OrderBy(x=>x.Field.Order).ThenBy(x=>x.Sequence).Select(x=>x.Field).ToArray();
        if(includeSet is not null)
        {
            var missing=includeSet.Except(ordered.Select(x=>x.Key),StringComparer.Ordinal).ToArray();
            if(missing.Length>0)throw new ArgumentException("Unknown or non-browsable properties: "+string.Join(", ",missing),nameof(include));
        }
        return new RTObjectGridSchema<T>(ordered);
    }
}

public sealed class RTObjectGridSource<T>:IRTGridSource
{
    private readonly IReadOnlyList<T> rows;
    private readonly IReadOnlyDictionary<string,Func<T,object?>> selectors;
    public RTObjectGridSchema<T> Schema{get;}
    public int RowCount=>rows.Count;
    public T GetRow(int row)=>rows[row];

    public RTObjectGridSource(IReadOnlyList<T> rows,RTObjectGridSchema<T>? schema=null)
    {
        this.rows=rows??throw new ArgumentNullException(nameof(rows));Schema=schema??RTObjectGridSchema<T>.Create();selectors=Schema.Selectors;
    }

    public object? GetValue(int row,string column)
    {
        if(row<0||row>=rows.Count)throw new ArgumentOutOfRangeException(nameof(row));
        if(!selectors.TryGetValue(column,out var selector))throw new ArgumentException("Unknown column.",nameof(column));
        return selector(rows[row]);
    }
}

public static class RTObjectGridBinding
{
    public static RTObjectGridSource<T> BindObjects<T>(this RTGridControl grid,IReadOnlyList<T> rows,RTObjectGridSchema<T>? schema=null)
    {
        ArgumentNullException.ThrowIfNull(grid);var source=new RTObjectGridSource<T>(rows,schema);grid.SetSource(source,source.Schema.Columns);
        foreach(var field in source.Schema.Fields)
        {
            var column=grid.Columns[field.Key];if(column is null)continue;
            column.Visible=field.Visible;
            if(!string.IsNullOrWhiteSpace(field.Format))column.DefaultCellStyle.Format=field.Format;
            if(IsNumeric(Nullable.GetUnderlyingType(field.ValueType)??field.ValueType))column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        }
        return source;
    }

    public static RTMemoryGridSource<T> BindQueryableObjects<T>(this RTGridControl grid,IReadOnlyList<T> rows,RTObjectGridSchema<T>? schema=null)
    {
        ArgumentNullException.ThrowIfNull(grid);schema??=RTObjectGridSchema<T>.Create();var source=new RTMemoryGridSource<T>(rows,schema.Selectors);grid.SetSource(source,schema.Columns);
        foreach(var field in schema.Fields)
        {
            var column=grid.Columns[field.Key];if(column is null)continue;column.Visible=field.Visible;
            if(!string.IsNullOrWhiteSpace(field.Format))column.DefaultCellStyle.Format=field.Format;
            if(IsNumeric(Nullable.GetUnderlyingType(field.ValueType)??field.ValueType))column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        }
        return source;
    }

    private static bool IsNumeric(Type type)=>type==typeof(byte)||type==typeof(sbyte)||type==typeof(short)||type==typeof(ushort)||type==typeof(int)||type==typeof(uint)||type==typeof(long)||type==typeof(ulong)||type==typeof(float)||type==typeof(double)||type==typeof(decimal);
}
