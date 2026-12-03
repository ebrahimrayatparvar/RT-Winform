using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Export;
public enum RTExportDateMode{TypedGregorian,DisplayCalendarText,IsoText}
public sealed record RTExportOptions(RTExportDateMode DateMode=RTExportDateMode.TypedGregorian,bool UseCurrentCultureForNumbers=false);
public static class RTGridExporter
{
    public static void WriteCsv(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTExportOptions? options=null)
    {
        options??=new(RTExportDateMode.IsoText);using var writer=new StreamWriter(output,new UTF8Encoding(true),4096,true);
        writer.WriteLine(string.Join(",",columns.Select(c=>Quote(c.Caption))));
        for(int row=0;row<source.RowCount;row++)writer.WriteLine(string.Join(",",columns.Select(c=>Quote(FormatText(source.GetValue(row,c.Key),options)))));
    }
    private static string FormatText(object? value,RTExportOptions options)=>value switch
    {
        null=>"",
        DateTime d=>options.DateMode==RTExportDateMode.DisplayCalendarText?RTCalendar.Format(d):d.ToString("O",CultureInfo.InvariantCulture),
        DateOnly d=>options.DateMode==RTExportDateMode.DisplayCalendarText?RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)):d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),
        IFormattable f=>f.ToString(null,options.UseCurrentCultureForNumbers?CultureInfo.CurrentCulture:CultureInfo.InvariantCulture)??"",
        _=>value.ToString()??""
    };
    private static string Quote(string value)
    {
        if(value.Length>0)
        {
            string trimmed=value.TrimStart();
            if(trimmed.StartsWith("=")||
               trimmed.StartsWith("+")||
               trimmed.StartsWith("-")||
               trimmed.StartsWith("@")||
               value[0] is '\t' or '\r' or '\n')
            {
                value="'"+value;
            }
        }

        return "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    public static void WriteXlsx(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTExportOptions? options=null)
    {
        options??=new();if(columns.Count is <1 or >16384||source.RowCount>1048575)throw new ArgumentOutOfRangeException(nameof(columns),"Excel worksheet limits exceeded.");
        using var zip=new ZipArchive(output,ZipArchiveMode.Create,true);
        void Part(string path,string content){using var w=new StreamWriter(zip.CreateEntry(path).Open(),new UTF8Encoding(false));w.Write(content);}
        Part("[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/><Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/></Types>");
        Part("_rels/.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        Part("xl/workbook.xml","<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        Part("xl/_rels/workbook.xml.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/></Relationships>");
        Part("xl/styles.xml","<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><numFmts count=\"1\"><numFmt numFmtId=\"164\" formatCode=\"yyyy-mm-dd\"/></numFmts><fonts count=\"1\"><font><sz val=\"11\"/><name val=\"Calibri\"/></font></fonts><fills count=\"1\"><fill><patternFill patternType=\"none\"/></fill></fills><borders count=\"1\"><border/></borders><cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs><cellXfs count=\"2\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/><xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyNumberFormat=\"1\"/></cellXfs></styleSheet>");
        const string ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream=zip.CreateEntry("xl/worksheets/sheet1.xml").Open();using var xml=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false)});
        xml.WriteStartElement("worksheet",ns);xml.WriteStartElement("sheetData",ns);
        for(int row=-1;row<source.RowCount;row++)
        {
            xml.WriteStartElement("row",ns);
            foreach(var col in columns)
            {
                object? value=row==-1?col.Caption:source.GetValue(row,col.Key);xml.WriteStartElement("c",ns);
                if(row>=0&&options.DateMode==RTExportDateMode.TypedGregorian&&value is DateTime date){xml.WriteAttributeString("s","1");xml.WriteElementString("v",ns,date.Date.ToOADate().ToString("R",CultureInfo.InvariantCulture));}
                else if(row>=0&&options.DateMode==RTExportDateMode.TypedGregorian&&value is DateOnly day){xml.WriteAttributeString("s","1");xml.WriteElementString("v",ns,day.ToDateTime(TimeOnly.MinValue).ToOADate().ToString("R",CultureInfo.InvariantCulture));}
                else if(value is bool b){xml.WriteAttributeString("t","b");xml.WriteElementString("v",ns,b?"1":"0");}
                else if(value is byte or sbyte or short or ushort or int or uint or long or ulong or decimal||value is double d&&double.IsFinite(d)||value is float f&&float.IsFinite(f)){xml.WriteElementString("v",ns,Convert.ToString(value,CultureInfo.InvariantCulture));}
                else
                {
                    string text=value is DateTime dt&&options.DateMode==RTExportDateMode.DisplayCalendarText?RTCalendar.Format(dt):value is DateOnly dd&&options.DateMode==RTExportDateMode.DisplayCalendarText?RTCalendar.Format(dd.ToDateTime(TimeOnly.MinValue)):FormatText(value,options);
                    xml.WriteAttributeString("t","inlineStr");xml.WriteStartElement("is",ns);xml.WriteStartElement("t",ns);xml.WriteAttributeString("xml","space","http://www.w3.org/XML/1998/namespace","preserve");xml.WriteString(text);xml.WriteEndElement();xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
        }
        xml.WriteEndElement();xml.WriteEndElement();
    }
}
