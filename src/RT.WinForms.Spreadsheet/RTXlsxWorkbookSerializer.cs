using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace RT.WinForms.Spreadsheet;

public static class RTXlsxWorkbookSerializer
{
    private static readonly XNamespace Main="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel="http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRel="http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace Ct="http://schemas.openxmlformats.org/package/2006/content-types";

    public static void Write(string path,RTWorkbookControl workbook)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);ArgumentNullException.ThrowIfNull(workbook);
        using var stream=File.Create(path);Write(stream,workbook);
    }

    public static void Write(Stream output,RTWorkbookControl workbook)
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(workbook);
        using var zip=new ZipArchive(output,ZipArchiveMode.Create,true,Encoding.UTF8);
        var sheets=workbook.Sheets.ToArray();var styles=new RTXlsxStyleCatalog(workbook);
        WriteXml(zip,"[Content_Types].xml",ContentTypes(sheets.Length));
        WriteXml(zip,"_rels/.rels",RootRelationships());
        WriteXml(zip,"xl/workbook.xml",WorkbookXml(sheets));
        WriteXml(zip,"xl/_rels/workbook.xml.rels",WorkbookRelationships(sheets.Length));
        WriteXml(zip,"xl/styles.xml",styles.BuildXml());
        for(int i=0;i<sheets.Length;i++)
        {
            WriteXml(zip,$"xl/worksheets/sheet{i+1}.xml",SheetXml(sheets[i].Spreadsheet,styles));
            WriteSheetHyperlinkRelationships(zip,i+1,sheets[i].Spreadsheet);
        }
    }

    public static void Read(string path,RTWorkbookControl workbook)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);using var stream=File.OpenRead(path);Read(stream,workbook);
    }

    public static void Read(Stream input,RTWorkbookControl workbook)
    {
        ArgumentNullException.ThrowIfNull(input);ArgumentNullException.ThrowIfNull(workbook);
        using var zip=new ZipArchive(input,ZipArchiveMode.Read,true,Encoding.UTF8);
        var workbookEntry=zip.GetEntry("xl/workbook.xml")??throw new FormatException("XLSX workbook.xml is missing.");
        var relEntry=zip.GetEntry("xl/_rels/workbook.xml.rels")??throw new FormatException("XLSX workbook relationships are missing.");
        var wb=Load(workbookEntry);var rels=Load(relEntry);
        var relationMap=rels.Root?.Elements(PackageRel+"Relationship").Where(x=>x.Attribute("Id") is not null).ToDictionary(x=>(string)x.Attribute("Id")!,x=>(string?)x.Attribute("Target")??"",StringComparer.Ordinal)??new();
        var shared=ReadSharedStrings(zip);
        var importedStyles=RTXlsxStyleReader.Read(zip);

        var sheetDefs=wb.Root?.Element(Main+"sheets")?.Elements(Main+"sheet").Select(x=>(
            Name:(string?)x.Attribute("name")??"Sheet",
            RelId:(string?)x.Attribute(Rel+"id")??"")).ToArray()??Array.Empty<(string,string)>();
        if(sheetDefs.Length==0)throw new FormatException("XLSX contains no worksheets.");

        workbook.ResetWorkbook();
        foreach(var def in sheetDefs)
        {
            if(!relationMap.TryGetValue(def.RelId,out var target))continue;
            string normalized=NormalizeWorksheetTarget(target);var entry=zip.GetEntry(normalized);if(entry is null)continue;
            var sheet=workbook.AddSheet(def.Name).Spreadsheet;var hyperlinkRels=ReadWorksheetHyperlinkRelationships(zip,normalized);ReadSheet(entry,sheet,shared,importedStyles,hyperlinkRels);
            sheet.Model.AcceptChanges();
        }
        var defined=wb.Root?.Element(Main+"definedNames")?.Elements(Main+"definedName")??Enumerable.Empty<XElement>();
        foreach(var item in defined)
        {
            if(!int.TryParse((string?)item.Attribute("localSheetId"),NumberStyles.Integer,CultureInfo.InvariantCulture,out int sheetIndex)||sheetIndex<0||sheetIndex>=workbook.Sheets.Count)continue;
            string name=(string?)item.Attribute("name")??"";if(string.IsNullOrWhiteSpace(name)||!TryParseExcelRange(item.Value,out var range))continue;
            try{workbook.Sheets[sheetIndex].Spreadsheet.Model.DefineName(name,range);}catch(ArgumentException){}
        }
        workbook.EnsureWorkbookHasSheet();
        if(workbook.Sheets.Count>0)workbook.SelectSheet(workbook.Sheets[0].Name);
    }

    private static XDocument ContentTypes(int count)
    {
        var root=new XElement(Ct+"Types",
            new XElement(Ct+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),
            new XElement(Ct+"Override",new XAttribute("PartName","/xl/workbook.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
            new XElement(Ct+"Override",new XAttribute("PartName","/xl/styles.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
        for(int i=1;i<=count;i++)root.Add(new XElement(Ct+"Override",new XAttribute("PartName",$"/xl/worksheets/sheet{i}.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),root);
    }

    private static XDocument RootRelationships()=>new(new XDeclaration("1.0","UTF-8","yes"),
        new XElement(PackageRel+"Relationships",
            new XElement(PackageRel+"Relationship",new XAttribute("Id","rId1"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),new XAttribute("Target","xl/workbook.xml"))));

    private static XDocument WorkbookXml(IReadOnlyList<RTWorkbookSheet> sheets)
    {
        var root=new XElement(Main+"workbook",new XAttribute(XNamespace.Xmlns+"r",Rel));
        var list=new XElement(Main+"sheets");
        for(int i=0;i<sheets.Count;i++)list.Add(new XElement(Main+"sheet",new XAttribute("name",SafeSheetName(sheets[i].Name)),new XAttribute("sheetId",i+1),new XAttribute(Rel+"id",$"rId{i+1}")));
        root.Add(list);
        var names=new XElement(Main+"definedNames");bool any=false;
        for(int i=0;i<sheets.Count;i++)foreach(var pair in sheets[i].Spreadsheet.Model.NamedRanges)
        {
            names.Add(new XElement(Main+"definedName",new XAttribute("name",pair.Key),new XAttribute("localSheetId",i),ExcelRangeReference(sheets[i].Name,pair.Value)));any=true;
        }
        if(any)root.Add(names);
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),root);
    }

    private static XDocument WorkbookRelationships(int count)
    {
        var root=new XElement(PackageRel+"Relationships");
        for(int i=1;i<=count;i++)root.Add(new XElement(PackageRel+"Relationship",new XAttribute("Id",$"rId{i}"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),new XAttribute("Target",$"worksheets/sheet{i}.xml")));
        root.Add(new XElement(PackageRel+"Relationship",new XAttribute("Id",$"rId{count+1}"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),new XAttribute("Target","styles.xml")));
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),root);
    }

    private static XDocument StylesXml()
    {
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),
            new XElement(Main+"styleSheet",
                new XElement(Main+"numFmts",new XAttribute("count",1),new XElement(Main+"numFmt",new XAttribute("numFmtId",164),new XAttribute("formatCode","yyyy-mm-dd hh:mm:ss"))),
                new XElement(Main+"fonts",new XAttribute("count",1),new XElement(Main+"font",new XElement(Main+"sz",new XAttribute("val",11)),new XElement(Main+"name",new XAttribute("val","Calibri")))),
                new XElement(Main+"fills",new XAttribute("count",2),new XElement(Main+"fill",new XElement(Main+"patternFill",new XAttribute("patternType","none"))),new XElement(Main+"fill",new XElement(Main+"patternFill",new XAttribute("patternType","gray125")))),
                new XElement(Main+"borders",new XAttribute("count",1),new XElement(Main+"border",new XElement(Main+"left"),new XElement(Main+"right"),new XElement(Main+"top"),new XElement(Main+"bottom"),new XElement(Main+"diagonal"))),
                new XElement(Main+"cellStyleXfs",new XAttribute("count",1),new XElement(Main+"xf",new XAttribute("numFmtId",0),new XAttribute("fontId",0),new XAttribute("fillId",0),new XAttribute("borderId",0))),
                new XElement(Main+"cellXfs",new XAttribute("count",2),
                    new XElement(Main+"xf",new XAttribute("numFmtId",0),new XAttribute("fontId",0),new XAttribute("fillId",0),new XAttribute("borderId",0),new XAttribute("xfId",0)),
                    new XElement(Main+"xf",new XAttribute("numFmtId",164),new XAttribute("fontId",0),new XAttribute("fillId",0),new XAttribute("borderId",0),new XAttribute("xfId",0),new XAttribute("applyNumberFormat",1))),
                new XElement(Main+"cellStyles",new XAttribute("count",1),new XElement(Main+"cellStyle",new XAttribute("name","Normal"),new XAttribute("xfId",0),new XAttribute("builtinId",0)))));
    }

    private static XDocument SheetXml(RTSpreadsheetControl sheet,RTXlsxStyleCatalog styles)
    {
        var data=new XElement(Main+"sheetData");
        foreach(var group in sheet.Model.StoredCells().GroupBy(x=>x.Address.Row).OrderBy(x=>x.Key))
        {
            var row=new XElement(Main+"row",new XAttribute("r",group.Key+1));
            foreach(var cell in group.OrderBy(x=>x.Address.Column))
            {
                var address=cell.Address.ToString();var element=new XElement(Main+"c",new XAttribute("r",address));
                bool isDate=cell.RawValue is DateTime or DateOnly;if(cell.Formula is not null)try{isDate=sheet.Model.GetValue(cell.Address) is DateTime or DateOnly;}catch{}
                int styleIndex=styles.IndexOf(sheet.Model.GetStyle(cell.Address),isDate);if(styleIndex>0)element.SetAttributeValue("s",styleIndex);
                if(cell.Formula is not null)
                {
                    element.Add(new XElement(Main+"f",NormalizeFormulaForExcel(cell.Formula)));
                    object? cached=null;try{cached=sheet.Model.GetValue(cell.Address);}catch{}
                    AddFormulaCachedValue(element,cached);

                }
                else AddValue(element,cell.RawValue);

                row.Add(element);
            }
            data.Add(row);
        }
        var root=new XElement(Main+"worksheet",new XAttribute(XNamespace.Xmlns+"r",Rel),data);
        if(sheet.MergedRanges.Count>0)
        {
            var merges=new XElement(Main+"mergeCells",new XAttribute("count",sheet.MergedRanges.Count));
            foreach(var range in sheet.MergedRanges)merges.Add(new XElement(Main+"mergeCell",new XAttribute("ref",range.ToString())));
            root.Add(merges);
        }
        var links=sheet.Model.StoredMetadata().Where(x=>!string.IsNullOrWhiteSpace(x.Hyperlink)).ToArray();
        if(links.Length>0)
        {
            var hyperlinks=new XElement(Main+"hyperlinks");for(int i=0;i<links.Length;i++)hyperlinks.Add(new XElement(Main+"hyperlink",new XAttribute("ref",links[i].Address.ToString()),new XAttribute(Rel+"id",$"rId{i+1}")));
            root.Add(hyperlinks);
        }
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),root);
    }

    private static void AddFormulaCachedValue(XElement cell,object? value)
    {
        switch(value)
        {
            case null: break;
            case string s:cell.SetAttributeValue("t","str");cell.Add(new XElement(Main+"v",s));break;
            case bool b:cell.SetAttributeValue("t","b");cell.Add(new XElement(Main+"v",b?"1":"0"));break;
            case DateOnly d:cell.Add(new XElement(Main+"v",ExcelSerial(d.ToDateTime(TimeOnly.MinValue)).ToString("R",CultureInfo.InvariantCulture)));break;
            case DateTime d:cell.Add(new XElement(Main+"v",ExcelSerial(d).ToString("R",CultureInfo.InvariantCulture)));break;
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:cell.Add(new XElement(Main+"v",Convert.ToString(value,CultureInfo.InvariantCulture)));break;
            default:cell.SetAttributeValue("t","str");cell.Add(new XElement(Main+"v",Convert.ToString(value,CultureInfo.CurrentCulture)??""));break;
        }
    }

    private static void AddValue(XElement cell,object? value)
    {
        switch(value)
        {
            case null: break;
            case string s:
                cell.SetAttributeValue("t","inlineStr");cell.Add(new XElement(Main+"is",new XElement(Main+"t",new XAttribute(XNamespace.Xml+"space","preserve"),s)));break;
            case bool b:
                cell.SetAttributeValue("t","b");cell.Add(new XElement(Main+"v",b?"1":"0"));break;
            case DateOnly d:
                cell.Add(new XElement(Main+"v",ExcelSerial(d.ToDateTime(TimeOnly.MinValue)).ToString("R",CultureInfo.InvariantCulture)));break;
            case DateTime d:
                cell.Add(new XElement(Main+"v",ExcelSerial(d).ToString("R",CultureInfo.InvariantCulture)));break;
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                cell.Add(new XElement(Main+"v",Convert.ToString(value,CultureInfo.InvariantCulture)));break;
            default:
                cell.SetAttributeValue("t","inlineStr");cell.Add(new XElement(Main+"is",new XElement(Main+"t",Convert.ToString(value,CultureInfo.CurrentCulture)??"")));break;
        }
    }

    private static void ReadSheet(ZipArchiveEntry entry,RTSpreadsheetControl sheet,IReadOnlyList<string> shared,IReadOnlyDictionary<int,RTXlsxImportedStyle> styles,IReadOnlyDictionary<string,string> hyperlinkRelations)
    {
        var doc=Load(entry);var cells=doc.Descendants(Main+"c").ToArray();
        int maxRow=0,maxCol=0;
        foreach(var cell in cells)
        {
            string? reference=(string?)cell.Attribute("r");if(!RTCellAddress.TryParse(reference??"",out var address))continue;
            maxRow=Math.Max(maxRow,address.Row+1);maxCol=Math.Max(maxCol,address.Column+1);
        }
        sheet.SheetRows=Math.Max(sheet.SheetRows,Math.Min(1_048_576,Math.Max(1,maxRow)));
        sheet.SheetColumns=Math.Max(sheet.SheetColumns,Math.Min(16_384,Math.Max(1,maxCol)));
        foreach(var cell in cells)
        {
            string? reference=(string?)cell.Attribute("r");if(!RTCellAddress.TryParse(reference??"",out var address))continue;
            int styleIndex=(int?)cell.Attribute("s")??0;styles.TryGetValue(styleIndex,out var importedStyle);
            string? formula=cell.Element(Main+"f")?.Value;if(!string.IsNullOrWhiteSpace(formula)){sheet.Model.SetFormula(address,NormalizeFormulaFromExcel(formula));if(importedStyle?.Style is not null)sheet.Model.SetStyle(address,importedStyle.Style);continue;}
            string type=(string?)cell.Attribute("t")??"";string? raw=cell.Element(Main+"v")?.Value;object? value=type switch{
                "inlineStr"=>cell.Element(Main+"is")?.Element(Main+"t")?.Value??"",
                "s"=>int.TryParse(raw,NumberStyles.Integer,CultureInfo.InvariantCulture,out var ix)&&ix>=0&&ix<shared.Count?shared[ix]:"",
                "b"=>raw=="1",
                "str"=>raw??"",
                _=>ReadNumeric(raw,importedStyle?.IsDate==true)};
            sheet.Model.SetValue(address,value);if(importedStyle?.Style is not null)sheet.Model.SetStyle(address,importedStyle.Style);
        }
        var merged=doc.Descendants(Main+"mergeCell").Select(x=>(string?)x.Attribute("ref")).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>RTCellRange.TryParse(x!,out var range)?range:(RTCellRange?)null).Where(x=>x is not null).Select(x=>x!.Value).ToArray();
        if(merged.Length>0)sheet.SetMergedRanges(merged);
        foreach(var hyperlink in doc.Descendants(Main+"hyperlink"))
        {
            string? reference=(string?)hyperlink.Attribute("ref"),id=(string?)hyperlink.Attribute(Rel+"id");if(reference is null||id is null||!hyperlinkRelations.TryGetValue(id,out var target)||!RTCellAddress.TryParse(reference,out var address))continue;
            sheet.Model.SetHyperlink(address,target);
        }
    }

    private static object? ReadNumeric(string? raw,bool isDate)
    {
        if(string.IsNullOrWhiteSpace(raw))return null;if(!double.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out var number))return raw;
        if(isDate)return FromExcelSerial(number);
        if(number>=(double)decimal.MinValue&&number<=(double)decimal.MaxValue)return (decimal)number;
        return number;
    }

    private static IReadOnlyList<string> ReadSharedStrings(ZipArchive zip)
    {
        var entry=zip.GetEntry("xl/sharedStrings.xml");if(entry is null)return Array.Empty<string>();var doc=Load(entry);
        return doc.Root?.Elements(Main+"si").Select(si=>string.Concat(si.Descendants(Main+"t").Select(t=>t.Value))).ToArray()??Array.Empty<string>();
    }

    private static IReadOnlyDictionary<int,bool> ReadStyleKinds(ZipArchive zip)
    {
        var result=new Dictionary<int,bool>();var entry=zip.GetEntry("xl/styles.xml");if(entry is null)return result;var doc=Load(entry);
        var custom=doc.Root?.Element(Main+"numFmts")?.Elements(Main+"numFmt").ToDictionary(x=>(int?)x.Attribute("numFmtId")??-1,x=>(string?)x.Attribute("formatCode")??"")??new();
        var xfs=doc.Root?.Element(Main+"cellXfs")?.Elements(Main+"xf").ToArray()??Array.Empty<XElement>();
        for(int i=0;i<xfs.Length;i++){int id=(int?)xfs[i].Attribute("numFmtId")??0;result[i]=IsDateFormat(id,custom.TryGetValue(id,out var code)?code:null);}
        return result;
    }

    private static bool IsDateFormat(int id,string? code)
    {
        if(id is >=14 and <=22 or >=45 and <=47)return true;if(string.IsNullOrEmpty(code))return false;
        string cleaned=code.Replace("\\","").Replace("\"","").ToLowerInvariant();return cleaned.Contains('y')||cleaned.Contains('d')||cleaned.Contains("hh")||cleaned.Contains("ss");
    }

    private static void WriteSheetHyperlinkRelationships(ZipArchive zip,int sheetIndex,RTSpreadsheetControl sheet)
    {
        var links=sheet.Model.StoredMetadata().Where(x=>!string.IsNullOrWhiteSpace(x.Hyperlink)).ToArray();if(links.Length==0)return;
        var root=new XElement(PackageRel+"Relationships");
        for(int i=0;i<links.Length;i++)root.Add(new XElement(PackageRel+"Relationship",new XAttribute("Id",$"rId{i+1}"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink"),new XAttribute("Target",links[i].Hyperlink!),new XAttribute("TargetMode","External")));
        WriteXml(zip,$"xl/worksheets/_rels/sheet{sheetIndex}.xml.rels",new XDocument(new XDeclaration("1.0","UTF-8","yes"),root));
    }

    private static IReadOnlyDictionary<string,string> ReadWorksheetHyperlinkRelationships(ZipArchive zip,string worksheetPath)
    {
        int slash=worksheetPath.LastIndexOf('/');string folder=slash>=0?worksheetPath[..slash]:"xl/worksheets";string file=slash>=0?worksheetPath[(slash+1)..]:worksheetPath;
        var entry=zip.GetEntry(folder+"/_rels/"+file+".rels");if(entry is null)return new Dictionary<string,string>();
        var doc=Load(entry);return doc.Root?.Elements(PackageRel+"Relationship").Where(x=>(string?)x.Attribute("Type")=="http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink").ToDictionary(x=>(string?)x.Attribute("Id")??"",x=>(string?)x.Attribute("Target")??"",StringComparer.Ordinal)??new Dictionary<string,string>();
    }

    private static string ExcelRangeReference(string sheetName,RTCellRange range)
    {
        static string Absolute(RTCellAddress a)=>"$"+RTCellAddress.ColumnName(a.Column)+"$"+(a.Row+1).ToString(CultureInfo.InvariantCulture);
        return RTFormulaReferences.QuoteSheetName(sheetName)+"!"+Absolute(range.Start)+":"+Absolute(range.End);
    }

    private static bool TryParseExcelRange(string text,out RTCellRange range)
    {
        range=default;if(string.IsNullOrWhiteSpace(text))return false;int bang=text.LastIndexOf('!');string refs=bang>=0?text[(bang+1)..]:text;
        refs=refs.Replace("$","",StringComparison.Ordinal);return RTCellRange.TryParse(refs,out range);
    }

    private static string NormalizeWorksheetTarget(string target)
    {
        target=target.Replace('\\','/').TrimStart('/');while(target.StartsWith("../",StringComparison.Ordinal))target=target[3..];
        return target.StartsWith("xl/",StringComparison.OrdinalIgnoreCase)?target:"xl/"+target;
    }

    private static string NormalizeFormulaForExcel(string formula)=>formula.TrimStart('=');
    private static string NormalizeFormulaFromExcel(string formula)=>formula.TrimStart('=');
    private static double ExcelSerial(DateTime value)=>value.ToOADate();
    private static DateTime FromExcelSerial(double value)=>DateTime.FromOADate(value);

    private static string SafeSheetName(string name)
    {
        string cleaned=new(name.Where(ch=>ch is not ':' and not '\\' and not '/' and not '?' and not '*' and not '[' and not ']').Take(31).ToArray());
        return string.IsNullOrWhiteSpace(cleaned)?"Sheet":cleaned;
    }

    private static void WriteXml(ZipArchive zip,string path,XDocument doc)
    {
        var entry=zip.CreateEntry(path,CompressionLevel.Optimal);using var stream=entry.Open();using var writer=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=false,CloseOutput=false});doc.Save(writer);
    }
    private static XDocument Load(ZipArchiveEntry entry){using var stream=entry.Open();return XDocument.Load(stream,LoadOptions.PreserveWhitespace);}
}
