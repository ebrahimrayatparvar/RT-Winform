using System.Globalization;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;

public sealed record RTGroupSummary(string Column,RTSummaryKind Kind);
public enum RTGroupInterval{Value,Date,Year,YearMonth,FirstLetter,NumericRange}
public sealed record RTGroupDescriptor(string Column,RTGroupInterval Interval=RTGroupInterval.Value,decimal NumericRangeSize=100m,string? Caption=null);
public sealed record RTNumericGroupKey(decimal Start,decimal End)
{
    public override string ToString()=>$"{Start:G} – {End:G}";
}

/// <summary>Expandable multi-level grouping with typed source rows, intervals and stable group paths.</summary>
public sealed class RTNestedGridSource:IRTGridSource
{
    private sealed class Node
    {
        public required int Id;public required int Level;public object? Key;public required int[] Rows;public List<Node> Children=new();
    }
    private readonly IRTGridSource source;
    private readonly RTGroupDescriptor[] groups;
    private readonly string labelColumn;
    private readonly RTGroupSummary[] summaries;
    private readonly List<Node> roots;
    private readonly HashSet<int> collapsed=new();
    private readonly List<(Node? Group,int Row)> visible=new();
    private int nextId;

    public RTNestedGridSource(IRTGridSource source,IEnumerable<string> groupColumns,string labelColumn,IEnumerable<RTGroupSummary>? summaries=null)
        :this(source,groupColumns.Select(x=>new RTGroupDescriptor(x)),labelColumn,summaries){}

    public RTNestedGridSource(IRTGridSource source,IEnumerable<RTGroupDescriptor> descriptors,string labelColumn,IEnumerable<RTGroupSummary>? summaries=null)
    {
        this.source=source??throw new ArgumentNullException(nameof(source));groups=descriptors?.ToArray()??throw new ArgumentNullException(nameof(descriptors));
        this.labelColumn=labelColumn;this.summaries=summaries?.ToArray()??Array.Empty<RTGroupSummary>();
        if(groups.Length is <1 or >16||groups.Any(x=>string.IsNullOrWhiteSpace(x.Column))||groups.Select(x=>x.Column).Distinct(StringComparer.Ordinal).Count()!=groups.Length)throw new ArgumentException("Supply 1–16 distinct grouping columns.",nameof(descriptors));
        if(groups.Any(x=>x.Interval==RTGroupInterval.NumericRange&&x.NumericRangeSize<=0))throw new ArgumentException("Numeric range size must be positive.",nameof(descriptors));
        roots=Build(Enumerable.Range(0,source.RowCount).ToArray(),0);Rebuild();
    }

    private List<Node> Build(int[] rows,int level)
    {
        var descriptor=groups[level];var result=new List<Node>();
        foreach(var group in rows.GroupBy(r=>GroupKey(source.GetValue(r,descriptor.Column),descriptor)))
        {
            var n=new Node{Id=nextId++,Level=level,Key=group.Key,Rows=group.ToArray()};
            if(level+1<groups.Length)n.Children=Build(n.Rows,level+1);result.Add(n);
        }
        return result;
    }

    private static object? GroupKey(object? value,RTGroupDescriptor descriptor)
    {
        if(value is null||value==DBNull.Value)return null;
        return descriptor.Interval switch
        {
            RTGroupInterval.Value=>value,
            RTGroupInterval.FirstLetter=>FirstLetter(value),
            RTGroupInterval.Date=>DateKey(value),
            RTGroupInterval.Year=>YearKey(value),
            RTGroupInterval.YearMonth=>YearMonthKey(value),
            RTGroupInterval.NumericRange=>RangeKey(value,descriptor.NumericRangeSize),
            _=>value
        };
    }
    private static object FirstLetter(object value){string s=Convert.ToString(value,CultureInfo.CurrentCulture)?.Trim()??string.Empty;return s.Length==0?"(empty)":s[..1].ToUpper(CultureInfo.CurrentCulture);}
    private static DateOnly DateKey(object value)=>value switch{DateTime d=>DateOnly.FromDateTime(d),DateOnly d=>d,_=>throw new ArgumentException("Date grouping requires DateTime or DateOnly values.")};
    private static int YearKey(object value)
    {
        DateTime date=value switch{DateTime d=>d,DateOnly d=>d.ToDateTime(TimeOnly.MinValue),_=>throw new ArgumentException("Year grouping requires DateTime or DateOnly values.")};
        return RTCalendar.DisplayCalendar==RTCalendarKind.Persian?new PersianCalendar().GetYear(date):date.Year;
    }
    private static string YearMonthKey(object value)
    {
        DateTime date=value switch{DateTime d=>d,DateOnly d=>d.ToDateTime(TimeOnly.MinValue),_=>throw new ArgumentException("Year/month grouping requires DateTime or DateOnly values.")};
        if(RTCalendar.DisplayCalendar==RTCalendarKind.Persian){var p=new PersianCalendar();return $"{p.GetYear(date):0000}/{p.GetMonth(date):00}";}
        return $"{date.Year:0000}/{date.Month:00}";
    }
    private static RTNumericGroupKey RangeKey(object value,decimal size)
    {
        decimal number=Convert.ToDecimal(value,CultureInfo.InvariantCulture);decimal start=Math.Floor(number/size)*size;return new(start,start+size);
    }

    public int RowCount=>visible.Count;
    public bool IsGroupRow(int row)=>visible[row].Group is not null;
    public int? GetSourceRow(int row)=>visible[row].Group is null?visible[row].Row:null;
    public IReadOnlyList<RTGroupDescriptor> Descriptors=>groups;
    public void Toggle(int row){var n=visible[row].Group;if(n is null)return;if(!collapsed.Add(n.Id))collapsed.Remove(n.Id);Rebuild();}
    public void ExpandAll(){collapsed.Clear();Rebuild();}
    public void CollapseAll(){foreach(var n in AllNodes(roots))collapsed.Add(n.Id);Rebuild();}
    private static IEnumerable<Node> AllNodes(IEnumerable<Node> nodes){foreach(var n in nodes){yield return n;foreach(var c in AllNodes(n.Children))yield return c;}}
    private void Rebuild(){visible.Clear();foreach(var n in roots)Append(n);}
    private void Append(Node n){visible.Add((n,-1));if(collapsed.Contains(n.Id))return;if(n.Children.Count>0){foreach(var child in n.Children)Append(child);}else foreach(int r in n.Rows)visible.Add((null,r));}
    private static string Display(object? value)=>value switch{DateTime d=>RTCalendar.Format(d),DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),null=>"(empty)",_=>Convert.ToString(value,CultureInfo.CurrentCulture)??string.Empty};

    public object? GetValue(int row,string column)
    {
        var entry=visible[row];if(entry.Group is not {} n)return source.GetValue(entry.Row,column);
        var descriptor=groups[n.Level];
        if(column==labelColumn)return new string(' ',n.Level*3)+(collapsed.Contains(n.Id)?"▸ ":"▾ ")+(descriptor.Caption??descriptor.Column)+": "+Display(n.Key)+" ("+n.Rows.Length+")";
        var summary=summaries.FirstOrDefault(s=>s.Column==column);if(summary is null)return null;
        if(summary.Kind==RTSummaryKind.Count)return n.Rows.Length;
        var values=n.Rows.Select(r=>source.GetValue(r,column)).Where(v=>v is not null&&v!=DBNull.Value);
        if(summary.Kind==RTSummaryKind.Sum)return values.Sum(v=>Convert.ToDecimal(v,CultureInfo.InvariantCulture));
        if(summary.Kind==RTSummaryKind.Average){decimal sum=0;int count=0;foreach(var v in values){sum+=Convert.ToDecimal(v,CultureInfo.InvariantCulture);count++;}return count==0?null:sum/count;}
        object? result=null;foreach(var v in values)if(result is null||(summary.Kind==RTSummaryKind.Minimum?RTGridQuery.CompareValue(v,result)<0:RTGridQuery.CompareValue(v,result)>0))result=v;return result;
    }
}