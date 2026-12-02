using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using RT.WinForms.Grid;
namespace RT.WinForms.Export;
public static class RTGridExporter
{
    // Exports the caller-provided view, not formatted cell strings.
    public static void WriteCsv(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns)
    {
        using var writer=new StreamWriter(output,new UTF8Encoding(true),4096,true);
        writer.WriteLine(string.Join(",",columns.Select(c=>Quote(c.Caption))));
        for(int row=0;row<source.RowCount;row++)writer.WriteLine(string.Join(",",columns.Select(c=>Quote(Format(source.GetValue(row,c.Key))))));
    }
    private static string Format(object? value)=>value switch{null=>"",DateTime d=>d.ToString("O",CultureInfo.InvariantCulture),DateOnly d=>d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture),IFormattable f=>f.ToString(null,CultureInfo.InvariantCulture)??"",_=>value.ToString()??""};
    private static string Quote(string value)
    { if(value.Length>0&&(value.TrimStart().StartsWith("=")||value.TrimStart().StartsWith("+")||value.TrimStart().StartsWith("-")||value.TrimStart().StartsWith("@")||value[0] is '\t' or '\r' or '\n'))value="'"+value;return "\""+value.Replace("\"","\"\"")+"\""; }
    // A minimal dependency-free XLSX workbook with inline strings and typed numbers.
    public static void WriteXlsx(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns)
    {
        if(columns.Count is < 1 or > 16384||source.RowCount>1048575)throw new ArgumentOutOfRangeException(nameof(columns),"Excel worksheet limits exceeded.");
        using var zip=new ZipArchive(output,ZipArchiveMode.Create,true);
        void Part(string path,string content){using var w=new StreamWriter(zip.CreateEntry(path).Open(),new UTF8Encoding(false));w.Write(content);}
        Part("[Content_Types].xml","<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/><Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/><Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/></Types>");
        Part("_rels/.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        Part("xl/workbook.xml","<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"Data\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        Part("xl/_rels/workbook.xml.rels","<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
        const string ns="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        using var stream=zip.CreateEntry("xl/worksheets/sheet1.xml").Open();using var xml=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false)});
        xml.WriteStartElement("worksheet",ns);xml.WriteStartElement("sheetData",ns);
        for(int row=-1;row<source.RowCount;row++)
        {xml.WriteStartElement("row",ns);foreach(var col in columns){object? v=row==-1?col.Caption:source.GetValue(row,col.Key);xml.WriteStartElement("c",ns);
            if(v is bool b){xml.WriteAttributeString("t","b");xml.WriteElementString("v",ns,b?"1":"0");}
            else if(v is byte or sbyte or short or ushort or int or uint or long or ulong or decimal || v is double d&&double.IsFinite(d)||v is float f&&float.IsFinite(f)){xml.WriteElementString("v",ns,Format(v));}
            else {xml.WriteAttributeString("t","inlineStr");xml.WriteStartElement("is",ns);xml.WriteStartElement("t",ns);xml.WriteAttributeString("xml","space","http://www.w3.org/XML/1998/namespace","preserve");xml.WriteString(Format(v));xml.WriteEndElement();xml.WriteEndElement();}
            xml.WriteEndElement();}xml.WriteEndElement();}
        xml.WriteEndElement();xml.WriteEndElement();
    }
}