using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;

public sealed record RTGridSummaryItem(string Column,RTSummaryKind Kind,string? Format=null,string? Caption=null);

public class RTGridSummaryFooter:Control
{
    private RTGridControl? grid;
    private IRTGridSource? source;
    private RTGridSummaryItem[] items=Array.Empty<RTGridSummaryItem>();
    private readonly Dictionary<string,string> values=new(StringComparer.Ordinal);
    [DefaultValue(28)]public int FooterHeight{get;set;}=28;
    [DefaultValue(250000)]public int MaxRowsForAggregates{get;set;}=250000;
    [DefaultValue(false)]public bool AllowLargeAggregates{get;set;}
    public RTGridSummaryFooter(){Height=28;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);RTThemeManager.Changed+=ThemeChanged;}
    public void Attach(RTGridControl value,IRTGridSource data,IEnumerable<RTGridSummaryItem> summaries)
    {
        ArgumentNullException.ThrowIfNull(value);ArgumentNullException.ThrowIfNull(data);ArgumentNullException.ThrowIfNull(summaries);
        Detach();grid=value;source=data;items=summaries.ToArray();
        foreach(var item in items)if(grid.Columns[item.Column] is null)throw new ArgumentException("Unknown summary column: "+item.Column,nameof(summaries));
        grid.ColumnWidthChanged+=GridChanged;grid.ColumnDisplayIndexChanged+=GridChanged;grid.ColumnStateChanged+=GridStateChanged;grid.Scroll+=GridScrolled;grid.Resize+=GridChanged;
        RefreshSummaries();
    }
    public void RefreshSummaries()
    {
        values.Clear();if(source is null)return;
        foreach(var item in items)
        {
            object? result;
            if(item.Kind==RTSummaryKind.Count)result=source.RowCount;
            else if(source.RowCount>MaxRowsForAggregates&&!AllowLargeAggregates){values[item.Column]="…";continue;}
            else result=Calculate(source,item.Column,item.Kind);
            string body=Format(result,item.Format);values[item.Column]=string.IsNullOrEmpty(item.Caption)?body:item.Caption+": "+body;
        }
        Invalidate();
    }
    private static object? Calculate(IRTGridSource source,string column,RTSummaryKind kind)
    {
        decimal sum=0;int numeric=0;object? extreme=null;
        for(int row=0;row<source.RowCount;row++)
        {
            object? v=source.GetValue(row,column);if(v is null||v==DBNull.Value)continue;
            if(kind is RTSummaryKind.Sum or RTSummaryKind.Average)
            {
                try{sum+=Convert.ToDecimal(v,CultureInfo.InvariantCulture);numeric++;}catch(Exception e)when(e is InvalidCastException or FormatException or OverflowException){}
            }
            else if(extreme is null||(kind==RTSummaryKind.Minimum?RTGridQuery.CompareValue(v,extreme)<0:RTGridQuery.CompareValue(v,extreme)>0))extreme=v;
        }
        return kind switch{RTSummaryKind.Sum=>sum,RTSummaryKind.Average=>numeric==0?null:sum/numeric,_=>extreme};
    }
    private static string Format(object? value,string? format)=>value switch
    {
        null=>string.Empty,
        DateTime d=>RTCalendar.Format(d),
        DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),
        IFormattable f=>f.ToString(format,CultureInfo.CurrentCulture)??string.Empty,
        _=>Convert.ToString(value,CultureInfo.CurrentCulture)??string.Empty
    };
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;e.Graphics.Clear(RTThemeManager.Profile.Palette.SurfaceAlt);if(grid is null)return;
        using var border=new Pen(t.Border);e.Graphics.DrawLine(border,0,0,Width,0);
        foreach(var item in items)
        {
            var col=grid.Columns[item.Column];if(col is null||!col.Visible)continue;var header=grid.GetCellDisplayRectangle(col.Index,-1,true);
            if(header.Width<=0)continue;var r=new Rectangle(header.X,1,header.Width,Math.Max(1,Height-2));e.Graphics.DrawLine(border,r.Right,0,r.Right,Height);
            if(values.TryGetValue(item.Column,out var text))TextRenderer.DrawText(e.Graphics,text,Font,Rectangle.Inflate(r,-5,0),t.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.Right:TextFormatFlags.Left));
        }
    }
    private void GridChanged(object? s,EventArgs e)=>Invalidate();
    private void GridStateChanged(object? s,DataGridViewColumnStateChangedEventArgs e)=>Invalidate();
    private void GridScrolled(object? s,ScrollEventArgs e)=>Invalidate();
    private void ThemeChanged(object? s,EventArgs e)=>Invalidate();
    private void Detach()
    {
        if(grid is null)return;grid.ColumnWidthChanged-=GridChanged;grid.ColumnDisplayIndexChanged-=GridChanged;grid.ColumnStateChanged-=GridStateChanged;grid.Scroll-=GridScrolled;grid.Resize-=GridChanged;grid=null;source=null;
    }
    protected override void Dispose(bool disposing){if(disposing){Detach();RTThemeManager.Changed-=ThemeChanged;}base.Dispose(disposing);}
}