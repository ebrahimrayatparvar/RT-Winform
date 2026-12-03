using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Export;

public sealed record RTJsonExportOptions(bool Indented=true,RTExportDateMode DateMode=RTExportDateMode.TypedGregorian,bool IncludeSchema=false);
public sealed record RTHtmlExportOptions(string Title="RT WinForms Export",bool RightToLeft=false,RTExportDateMode DateMode=RTExportDateMode.DisplayCalendarText,bool IncludeRowNumbers=false);

public static class RTStructuredExporter
{
    public static void WriteJson(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTJsonExportOptions? options=null)
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(columns);options??=new();
        using var writer=new Utf8JsonWriter(output,new JsonWriterOptions{Indented=options.Indented,Encoder=JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
        writer.WriteStartObject();
        if(options.IncludeSchema)
        {
            writer.WritePropertyName("columns");writer.WriteStartArray();
            foreach(var c in columns){writer.WriteStartObject();writer.WriteString("key",c.Key);writer.WriteString("caption",c.Caption);writer.WriteString("type",c.ValueType.FullName);writer.WriteEndObject();}
            writer.WriteEndArray();
        }
        writer.WritePropertyName("rows");writer.WriteStartArray();
        for(int row=0;row<source.RowCount;row++)
        {
            writer.WriteStartObject();
            foreach(var c in columns){writer.WritePropertyName(c.Key);WriteJsonValue(writer,source.GetValue(row,c.Key),options.DateMode);}
            writer.WriteEndObject();
        }
        writer.WriteEndArray();writer.WriteNumber("rowCount",source.RowCount);writer.WriteEndObject();writer.Flush();
    }

    private static void WriteJsonValue(Utf8JsonWriter writer,object? value,RTExportDateMode mode)
    {
        if(value is null||value==DBNull.Value){writer.WriteNullValue();return;}
        switch(value)
        {
            case string s:writer.WriteStringValue(s);break;
            case bool b:writer.WriteBooleanValue(b);break;
            case byte v:writer.WriteNumberValue(v);break;case sbyte v:writer.WriteNumberValue(v);break;case short v:writer.WriteNumberValue(v);break;case ushort v:writer.WriteNumberValue(v);break;
            case int v:writer.WriteNumberValue(v);break;case uint v:writer.WriteNumberValue(v);break;case long v:writer.WriteNumberValue(v);break;case ulong v:writer.WriteNumberValue(v);break;
            case decimal v:writer.WriteNumberValue(v);break;
            case double v when double.IsFinite(v):writer.WriteNumberValue(v);break;
            case float v when float.IsFinite(v):writer.WriteNumberValue(v);break;
            case DateTime d:
                if(mode==RTExportDateMode.DisplayCalendarText)writer.WriteStringValue(RTCalendar.Format(d));
                else if(mode==RTExportDateMode.IsoText)writer.WriteStringValue(d.ToString("O",CultureInfo.InvariantCulture));
                else writer.WriteStringValue(d);
                break;
            case DateOnly d:
                if(mode==RTExportDateMode.DisplayCalendarText)writer.WriteStringValue(RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)));
                else writer.WriteStringValue(d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
                break;
            case TimeOnly t:writer.WriteStringValue(t.ToString("HH:mm:ss.fffffff",CultureInfo.InvariantCulture));break;
            case Guid g:writer.WriteStringValue(g);break;
            default:writer.WriteStringValue(Convert.ToString(value,CultureInfo.CurrentCulture));break;
        }
    }

    public static void WriteHtml(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTHtmlExportOptions? options=null)
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(columns);options??=new();
        using var w=new StreamWriter(output,new UTF8Encoding(true),4096,true);
        string dir=options.RightToLeft?"rtl":"ltr",align=options.RightToLeft?"right":"left";
        w.Write("<!doctype html><html dir=\"");w.Write(dir);w.Write("\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>");
        w.Write(WebUtility.HtmlEncode(options.Title));w.Write("</title><style>body{font-family:Segoe UI,Tahoma,sans-serif;margin:24px;color:#1e293b}h1{font-size:20px}table{border-collapse:collapse;width:100%;font-size:13px}th{background:#ede9fe;font-weight:600}th,td{border:1px solid #d7dbea;padding:7px 9px;text-align:");
        w.Write(align);w.Write(";vertical-align:middle}tbody tr:nth-child(even){background:#f8fafc}.num{text-align:end;direction:ltr}</style></head><body><h1>");
        w.Write(WebUtility.HtmlEncode(options.Title));w.Write("</h1><table><thead><tr>");
        if(options.IncludeRowNumbers)w.Write("<th>#</th>");
        foreach(var c in columns){w.Write("<th>");w.Write(WebUtility.HtmlEncode(c.Caption));w.Write("</th>");}
        w.Write("</tr></thead><tbody>");
        for(int row=0;row<source.RowCount;row++)
        {
            w.Write("<tr>");if(options.IncludeRowNumbers){w.Write("<td class=\"num\">");w.Write((row+1).ToString(CultureInfo.InvariantCulture));w.Write("</td>");}
            foreach(var c in columns)
            {
                object? value=source.GetValue(row,c.Key);bool numeric=IsNumeric(value);w.Write(numeric?"<td class=\"num\">":"<td>");
                w.Write(WebUtility.HtmlEncode(Display(value,options.DateMode)));w.Write("</td>");
            }
            w.Write("</tr>");
        }
        w.Write("</tbody></table></body></html>");w.Flush();
    }

    private static bool IsNumeric(object? value)=>value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
    private static string Display(object? value,RTExportDateMode mode)=>value switch
    {
        null or DBNull=>string.Empty,
        DateTime d=>mode==RTExportDateMode.DisplayCalendarText?RTCalendar.Format(d):d.ToString("O",CultureInfo.InvariantCulture),
        DateOnly d=>mode==RTExportDateMode.DisplayCalendarText?RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)):d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),
        IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??string.Empty,
        _=>Convert.ToString(value,CultureInfo.CurrentCulture)??string.Empty
    };
}
