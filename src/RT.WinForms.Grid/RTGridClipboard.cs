using System.Globalization;
using System.Text;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public static class RTGridClipboard
{
    public static string BuildText(RTGridControl grid,bool includeHeaders=true,string separator="	")
    {
        ArgumentNullException.ThrowIfNull(grid);var columns=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).ToArray();
        var rows=grid.SelectedRows.Cast<DataGridViewRow>().Where(r=>!r.IsNewRow).OrderBy(r=>r.Index).ToArray();
        if(rows.Length==0&&grid.CurrentCell is not null)rows=new[]{grid.Rows[grid.CurrentCell.RowIndex]};
        var sb=new StringBuilder();if(includeHeaders)sb.AppendLine(string.Join(separator,columns.Select(c=>Escape(c.HeaderText,separator))));
        foreach(var row in rows){sb.AppendLine(string.Join(separator,columns.Select(c=>Escape(Display(grid.Source?.GetValue(row.Index,c.Name)),separator))));}
        return sb.ToString();
    }
    public static void Copy(RTGridControl grid,bool includeHeaders=true){string text=BuildText(grid,includeHeaders);if(text.Length>0)Clipboard.SetText(text);}
    private static string Display(object? value)=>value switch{null=>"",DateTime d=>RTCalendar.Format(d),DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??"",_=>Convert.ToString(value,CultureInfo.CurrentCulture)??""};
    private static string Escape(string value,string separator)=>value.Contains(separator)||value.Contains('"')||value.Contains('
')||value.Contains('')?"""+value.Replace(""","""")+""":value;
}
