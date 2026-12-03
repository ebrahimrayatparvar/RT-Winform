namespace RT.WinForms.Grid;
public sealed record RTGroupSummary(string Column, RTSummaryKind Kind);
/// <summary>Expandable multi-level grouping with typed source rows and stable group paths.</summary>
public sealed class RTNestedGridSource : IRTGridSource
{
    private sealed class Node
    {
        public required int Id;
        public required int Level;
        public object? Key;
        public required int[] Rows;
        public List<Node> Children = new();
    }
    private readonly IRTGridSource source;
    private readonly string[] keys;
    private readonly string labelColumn;
    private readonly RTGroupSummary[] summaries;
    private readonly List<Node> roots;
    private readonly HashSet<int> collapsed = new();
    private readonly List<(Node? Group,int Row)> visible = new();
    private int nextId;
    public RTNestedGridSource(IRTGridSource source,IEnumerable<string> groupColumns,string labelColumn,IEnumerable<RTGroupSummary>? summaries=null)
    {
        this.source=source??throw new ArgumentNullException(nameof(source));
        keys=groupColumns.ToArray();this.labelColumn=labelColumn;this.summaries=summaries?.ToArray()??Array.Empty<RTGroupSummary>();
        if(keys.Length is <1 or >16||keys.Any(string.IsNullOrWhiteSpace)||keys.Distinct().Count()!=keys.Length)throw new ArgumentException("Supply 1–16 distinct grouping columns.");
        roots=Build(Enumerable.Range(0,source.RowCount).ToArray(),0);Rebuild();
    }
    private List<Node> Build(int[] rows,int level)
    {
        var result=new List<Node>();
        foreach(var group in rows.GroupBy(r=>source.GetValue(r,keys[level])))
        {
            var n=new Node{Id=nextId++,Level=level,Key=group.Key,Rows=group.ToArray()};
            if(level+1<keys.Length)n.Children=Build(n.Rows,level+1);
            result.Add(n);
        }
        return result;
    }
    public int RowCount=>visible.Count;
    public bool IsGroupRow(int row)=>visible[row].Group is not null;
    public int? GetSourceRow(int row)=>visible[row].Group is null?visible[row].Row:null;
    public void Toggle(int row){var n=visible[row].Group;if(n is null)return;if(!collapsed.Add(n.Id))collapsed.Remove(n.Id);Rebuild();}
    public void ExpandAll(){collapsed.Clear();Rebuild();}
    public void CollapseAll(){foreach(var n in roots)collapsed.Add(n.Id);Rebuild();}
    private void Rebuild(){visible.Clear();foreach(var n in roots)Append(n);}
    private void Append(Node n){visible.Add((n,-1));if(collapsed.Contains(n.Id))return;if(n.Children.Count>0){foreach(var child in n.Children)Append(child);}else foreach(int r in n.Rows)visible.Add((null,r));}
    private string Display(object? value)=>value switch{DateTime d=>RT.WinForms.Core.RTCalendar.Format(d),DateOnly d=>RT.WinForms.Core.RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),null=>"(empty)",_=>Convert.ToString(value)??""};
    public object? GetValue(int row,string column)
    {
        var entry=visible[row];if(entry.Group is not {} n)return source.GetValue(entry.Row,column);
        if(column==labelColumn)return new string(' ',n.Level*3)+(collapsed.Contains(n.Id)?"▸ ":"▾ ")+keys[n.Level]+": "+Display(n.Key)+" ("+n.Rows.Length+")";
        var summary=summaries.FirstOrDefault(s=>s.Column==column);
        if(summary is null)return null;
        if(summary.Kind==RTSummaryKind.Count)return n.Rows.Length;
        var values=n.Rows.Select(r=>source.GetValue(r,column)).Where(v=>v is not null&&v!=DBNull.Value);
        if(summary.Kind==RTSummaryKind.Sum)return values.Sum(v=>Convert.ToDecimal(v,System.Globalization.CultureInfo.InvariantCulture));
        if(summary.Kind==RTSummaryKind.Average){var nums=values.Select(v=>Convert.ToDecimal(v,System.Globalization.CultureInfo.InvariantCulture));decimal sum=0;int count=0;foreach(var v in nums){sum+=v;count++;}return count==0?null:sum/count;}
        object? result=null;foreach(var v in values)if(result is null||(summary.Kind==RTSummaryKind.Minimum?RTGridQuery.CompareValue(v,result)<0:RTGridQuery.CompareValue(v,result)>0))result=v;return result;
    }
}