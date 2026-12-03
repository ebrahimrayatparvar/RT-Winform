using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTGridBand(string Caption,IReadOnlyList<string> Columns);
public class RTBandedGridControl:RTGridControl
{
    private RTGridBand[] bands=Array.Empty<RTGridBand>();
    private readonly Dictionary<string,RTGridBand> columnBands=new(StringComparer.Ordinal);
    [DefaultValue(26)]public int BandHeight{get;set;}=26;
    public RTBandedGridControl()
    {
        ColumnHeadersHeight=56;ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        CellPainting+=PaintHeader;RTThemeManager.Changed+=ThemeChangedForBands;
    }
    public void SetBands(IEnumerable<RTGridBand> values)
    {
        bands=values?.ToArray()??Array.Empty<RTGridBand>();columnBands.Clear();
        foreach(var band in bands)
        {
            if(string.IsNullOrWhiteSpace(band.Caption)||band.Columns.Count==0)throw new ArgumentException("Each band needs a caption and columns.",nameof(values));
            foreach(var key in band.Columns)
            {
                if(Columns[key] is null)throw new ArgumentException("Unknown band column: "+key,nameof(values));
                if(!columnBands.TryAdd(key,band))throw new ArgumentException("A column can belong to only one band.",nameof(values));
            }
        }
        Invalidate();
    }
    private void PaintHeader(object? sender,DataGridViewCellPaintingEventArgs e)
    {
        if(e.RowIndex!=-1||e.ColumnIndex<0||!columnBands.ContainsKey(Columns[e.ColumnIndex].Name))return;
        var t=RTThemeManager.Current;int band=Math.Clamp(LogicalToDeviceUnits(BandHeight),16,Math.Max(16,e.CellBounds.Height-18));
        e.PaintBackground(e.ClipBounds,true);
        var lower=new Rectangle(e.CellBounds.X,e.CellBounds.Y+band,e.CellBounds.Width,e.CellBounds.Height-band);
        TextRenderer.DrawText(e.Graphics,Columns[e.ColumnIndex].HeaderText,ColumnHeadersDefaultCellStyle.Font??Font,Rectangle.Inflate(lower,-4,-1),t.Text,
            TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft:(TextFormatFlags)0));
        using var border=new Pen(t.Border);e.Graphics.DrawRectangle(border,e.CellBounds.X,e.CellBounds.Y,e.CellBounds.Width-1,e.CellBounds.Height-1);e.Handled=true;
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);if(bands.Length==0||ColumnCount==0)return;
        var t=RTThemeManager.Current;int h=Math.Clamp(LogicalToDeviceUnits(BandHeight),16,Math.Max(16,ColumnHeadersHeight-18));
        foreach(var band in bands)
        {
            var cols=band.Columns.Select(k=>Columns[k]).Where(c=>c is not null&&c.Visible).Cast<DataGridViewColumn>().ToArray();if(cols.Length==0)continue;
            var rects=cols.Select(c=>GetCellDisplayRectangle(c.Index,-1,true)).Where(r=>r.Width>0).ToArray();if(rects.Length==0)continue;
            int left=rects.Min(r=>r.Left),right=rects.Max(r=>r.Right);var r=new Rectangle(left,rects[0].Top,right-left,h);
            using var b=new SolidBrush(RTThemeManager.Profile.Palette.SurfaceAlt);using var pen=new Pen(t.Border);e.Graphics.FillRectangle(b,r);e.Graphics.DrawRectangle(pen,r.X,r.Y,r.Width-1,r.Height-1);
            TextRenderer.DrawText(e.Graphics,band.Caption,Font,Rectangle.Inflate(r,-5,-1),t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        }
    }
    private void ThemeChangedForBands(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChangedForBands;base.Dispose(disposing);}
}