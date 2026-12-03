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
        WriteXml(zip,"[Content_Types].xml",ContentTypes(sheets));
        WriteXml(zip,"_rels/.rels",RootRelationships());
        WriteXml(zip,"xl/workbook.xml",WorkbookXml(sheets));
        WriteXml(zip,"xl/_rels/workbook.xml.rels",WorkbookRelationships(sheets.Length));
        WriteXml(zip,"xl/styles.xml",styles.BuildXml());
        for(int i=0;i<sheets.Length;i++)
        {
            WriteXml(zip,$"xl/worksheets/sheet{i+1}.xml",SheetXml(sheets[i].Spreadsheet,styles));
            WriteWorksheetRelationshipsAndNotes(zip,i+1,sheets[i].Spreadsheet);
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
        var differentialStyles=RTXlsxStyleReader.ReadDifferentialStyles(zip);

        var sheetDefs=wb.Root?.Element(Main+"sheets")?.Elements(Main+"sheet").Select(x=>(
            Name:(string?)x.Attribute("name")??"Sheet",
            RelId:(string?)x.Attribute(Rel+"id")??"")).ToArray()??Array.Empty<(string,string)>();
        if(sheetDefs.Length==0)throw new FormatException("XLSX contains no worksheets.");

        workbook.ResetWorkbook();
        foreach(var def in sheetDefs)
        {
            if(!relationMap.TryGetValue(def.RelId,out var target))continue;
            string normalized=NormalizeWorksheetTarget(target);var entry=zip.GetEntry(normalized);if(entry is null)continue;
            var sheet=workbook.AddSheet(def.Name).Spreadsheet;
            var worksheetRels=ReadWorksheetRelationships(zip,normalized);
            ReadSheet(entry,sheet,shared,importedStyles,differentialStyles,worksheetRels.Hyperlinks);
            ReadWorksheetNotes(zip,normalized,worksheetRels.CommentsTarget,sheet);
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

    private static XDocument ContentTypes(IReadOnlyList<RTWorkbookSheet> sheets)
    {
        bool hasVml=false;
        var root=new XElement(Ct+"Types",
            new XElement(Ct+"Default",new XAttribute("Extension","rels"),new XAttribute("ContentType","application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct+"Default",new XAttribute("Extension","xml"),new XAttribute("ContentType","application/xml")),
            new XElement(Ct+"Override",new XAttribute("PartName","/xl/workbook.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
            new XElement(Ct+"Override",new XAttribute("PartName","/xl/styles.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml")));
        for(int i=0;i<sheets.Count;i++)
        {
            int n=i+1;root.Add(new XElement(Ct+"Override",new XAttribute("PartName",$"/xl/worksheets/sheet{n}.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")));
            if(sheets[i].Spreadsheet.Model.StoredMetadata().Any(x=>!string.IsNullOrWhiteSpace(x.Note)))
            {
                root.Add(new XElement(Ct+"Override",new XAttribute("PartName",$"/xl/comments{n}.xml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.spreadsheetml.comments+xml")));hasVml=true;
            }
        }
        if(hasVml)root.Add(new XElement(Ct+"Default",new XAttribute("Extension","vml"),new XAttribute("ContentType","application/vnd.openxmlformats-officedocument.vmlDrawing")));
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
        if(sheet.ConditionalRules.Count>0)
        {
            int priority=1;
            foreach(var rule in sheet.ConditionalRules)
            {
                if(!RTCellRange.TryParse(rule.Range,out _))continue;
                root.Add(ConditionalFormattingXml(rule,styles.ConditionalStyleIndex(rule.Style),priority++));
            }
        }
        var validations=sheet.Model.StoredValidations().ToArray();
        if(validations.Length>0)
        {
            var validationRoot=new XElement(Main+"dataValidations",new XAttribute("count",validations.Length));
            foreach(var item in validations)validationRoot.Add(ValidationXml(item.Address,item.Validation));
            root.Add(validationRoot);
        }
        var links=sheet.Model.StoredMetadata().Where(x=>!string.IsNullOrWhiteSpace(x.Hyperlink)).ToArray();
        if(links.Length>0)
        {
            var hyperlinks=new XElement(Main+"hyperlinks");for(int i=0;i<links.Length;i++)hyperlinks.Add(new XElement(Main+"hyperlink",new XAttribute("ref",links[i].Address.ToString()),new XAttribute(Rel+"id",$"rId{i+1}")));
            root.Add(hyperlinks);
        }
        var notes=sheet.Model.StoredMetadata().Where(x=>!string.IsNullOrWhiteSpace(x.Note)).ToArray();
        if(notes.Length>0)
        {
            int vmlRelationId=links.Length+2;
            root.Add(new XElement(Main+"legacyDrawing",new XAttribute(Rel+"id",$"rId{vmlRelationId}")));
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

    private static void ReadSheet(ZipArchiveEntry entry,RTSpreadsheetControl sheet,IReadOnlyList<string> shared,IReadOnlyDictionary<int,RTXlsxImportedStyle> styles,IReadOnlyList<RTSpreadsheetCellStyle> differentialStyles,IReadOnlyDictionary<string,string> hyperlinkRelations)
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
        var importedRules=new List<RTSpreadsheetConditionalRule>();
        foreach(var group in doc.Descendants(Main+"conditionalFormatting"))
        {
            string ranges=(string?)group.Attribute("sqref")??"";
            foreach(var cfRule in group.Elements(Main+"cfRule"))
            {
                if(!TryReadConditionalRule(cfRule,differentialStyles,out var parsed))continue;
                foreach(var token in ranges.Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
                {
                    string rangeText=token.Replace("$","",StringComparison.Ordinal);if(!RTCellRange.TryParse(rangeText,out _))continue;
                    importedRules.Add(parsed with{Range=rangeText});
                }
            }
        }
        if(importedRules.Count>0)sheet.SetConditionalRules(importedRules);

        foreach(var element in doc.Descendants(Main+"dataValidation"))
        {
            if(!TryReadValidation(element,out var rule))continue;
            string refs=(string?)element.Attribute("sqref")??"";
            foreach(var token in refs.Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries))
            {
                if(RTCellRange.TryParse(token.Replace("$","",StringComparison.Ordinal),out var range))
                {
                    for(int row=range.FirstRow;row<=range.LastRow;row++)for(int col=range.FirstColumn;col<=range.LastColumn;col++)
                        sheet.Model.SetValidation(new(row,col),rule);
                }
                else if(RTCellAddress.TryParse(token.Replace("$","",StringComparison.Ordinal),out var address))sheet.Model.SetValidation(address,rule);
            }
        }
        var merged=doc.Descendants(Main+"mergeCell").Select(x=>(string?)x.Attribute("ref")).Where(x=>!string.IsNullOrWhiteSpace(x)).Select(x=>RTCellRange.TryParse(x!,out var range)?range:(RTCellRange?)null).Where(x=>x is not null).Select(x=>x!.Value).ToArray();
        if(merged.Length>0)sheet.SetMergedRanges(merged);
        foreach(var hyperlink in doc.Descendants(Main+"hyperlink"))
        {
            string? reference=(string?)hyperlink.Attribute("ref"),id=(string?)hyperlink.Attribute(Rel+"id");if(reference is null||id is null||!hyperlinkRelations.TryGetValue(id,out var target)||!RTCellAddress.TryParse(reference,out var address))continue;
            sheet.Model.SetHyperlink(address,target);
        }
    }

    private static XElement ConditionalFormattingXml(RTSpreadsheetConditionalRule rule,int dxfId,int priority)
    {
        var container=new XElement(Main+"conditionalFormatting",new XAttribute("sqref",rule.Range));
        string type,op;string? formula1=null,formula2=null,text=null;var first=RTCellRange.TryParse(rule.Range,out var range)?range.Start:new RTCellAddress(0,0);string cell=first.ToString();
        switch(rule.Operator)
        {
            case RTConditionalOperator.Equals:type="cellIs";op="equal";formula1=ConditionalValue(rule.Value);break;
            case RTConditionalOperator.NotEquals:type="cellIs";op="notEqual";formula1=ConditionalValue(rule.Value);break;
            case RTConditionalOperator.Greater:type="cellIs";op="greaterThan";formula1=ConditionalValue(rule.Value);break;
            case RTConditionalOperator.GreaterOrEqual:type="cellIs";op="greaterThanOrEqual";formula1=ConditionalValue(rule.Value);break;
            case RTConditionalOperator.Less:type="cellIs";op="lessThan";formula1=ConditionalValue(rule.Value);break;
            case RTConditionalOperator.LessOrEqual:type="cellIs";op="lessThanOrEqual";formula1=ConditionalValue(rule.Value);break;
            case RTConditionalOperator.Between:type="cellIs";op="between";formula1=ConditionalValue(rule.Value);formula2=ConditionalValue(rule.SecondValue);break;
            case RTConditionalOperator.Contains:
                type="containsText";op="containsText";text=rule.Value??"";formula1=$"NOT(ISERROR(SEARCH({ExcelQuoted(text)},{cell})))";break;
            case RTConditionalOperator.StartsWith:
                type="beginsWith";op="beginsWith";text=rule.Value??"";formula1=$"LEFT({cell},LEN({ExcelQuoted(text)}))={ExcelQuoted(text)}";break;
            case RTConditionalOperator.EndsWith:
                type="endsWith";op="endsWith";text=rule.Value??"";formula1=$"RIGHT({cell},LEN({ExcelQuoted(text)}))={ExcelQuoted(text)}";break;
            case RTConditionalOperator.IsBlank:type="containsBlanks";op="";formula1=$"LEN(TRIM({cell}))=0";break;
            case RTConditionalOperator.IsNotBlank:type="notContainsBlanks";op="";formula1=$"LEN(TRIM({cell}))>0";break;
            default:throw new ArgumentOutOfRangeException(nameof(rule));
        }
        var element=new XElement(Main+"cfRule",new XAttribute("type",type),new XAttribute("dxfId",dxfId),new XAttribute("priority",priority));
        if(op.Length>0)element.SetAttributeValue("operator",op);if(text is not null)element.SetAttributeValue("text",text);if(rule.StopIfTrue)element.SetAttributeValue("stopIfTrue",1);
        if(formula1 is not null)element.Add(new XElement(Main+"formula",formula1));if(formula2 is not null)element.Add(new XElement(Main+"formula",formula2));
        container.Add(element);return container;
    }

    private static bool TryReadConditionalRule(XElement element,IReadOnlyList<RTSpreadsheetCellStyle> styles,out RTSpreadsheetConditionalRule rule)
    {
        rule=new("A1",RTConditionalOperator.Equals,null,null,new());
        int dxfId=(int?)element.Attribute("dxfId")??-1;var style=dxfId>=0&&dxfId<styles.Count?styles[dxfId]:new RTSpreadsheetCellStyle();
        bool stop=(string?)element.Attribute("stopIfTrue") is "1" or "true" or "TRUE";
        string type=(string?)element.Attribute("type")??"",op=(string?)element.Attribute("operator")??"",text=(string?)element.Attribute("text")??"";
        var formulas=element.Elements(Main+"formula").Select(x=>x.Value).ToArray();string? value=formulas.Length>0?ConditionalValueFromExcel(formulas[0]):null,second=formulas.Length>1?ConditionalValueFromExcel(formulas[1]):null;
        RTConditionalOperator? mapped=type switch{
            "containsText"=>RTConditionalOperator.Contains,
            "beginsWith"=>RTConditionalOperator.StartsWith,
            "endsWith"=>RTConditionalOperator.EndsWith,
            "containsBlanks"=>RTConditionalOperator.IsBlank,
            "notContainsBlanks"=>RTConditionalOperator.IsNotBlank,
            "cellIs"=>op switch{
                "equal"=>RTConditionalOperator.Equals,"notEqual"=>RTConditionalOperator.NotEquals,
                "greaterThan"=>RTConditionalOperator.Greater,"greaterThanOrEqual"=>RTConditionalOperator.GreaterOrEqual,
                "lessThan"=>RTConditionalOperator.Less,"lessThanOrEqual"=>RTConditionalOperator.LessOrEqual,
                "between"=>RTConditionalOperator.Between,_=>(RTConditionalOperator?)null},
            _=>(RTConditionalOperator?)null};
        if(mapped is null)return false;
        if(mapped is RTConditionalOperator.Contains or RTConditionalOperator.StartsWith or RTConditionalOperator.EndsWith)value=text;
        if(mapped is RTConditionalOperator.IsBlank or RTConditionalOperator.IsNotBlank){value=null;second=null;}
        rule=new("A1",mapped.Value,value,second,style,stop);return true;
    }

    private static string ConditionalValue(string? value)
    {
        string text=(value??"").Trim();if(text.Length==0)return string.Concat("\"", "\"");
        if(decimal.TryParse(text,NumberStyles.Number,CultureInfo.CurrentCulture,out var number)||decimal.TryParse(text,NumberStyles.Number,CultureInfo.InvariantCulture,out number))
            return number.ToString(CultureInfo.InvariantCulture);
        if(RT.WinForms.Core.RTCalendar.TryParse(text,out var date))return $"DATE({date.Year},{date.Month},{date.Day})";
        return ExcelQuoted(text);
    }
    private static string ConditionalValueFromExcel(string text)
    {
        text=(text??"").Trim();
        if(text.StartsWith("DATE(",StringComparison.OrdinalIgnoreCase)&&text.EndsWith(')'))
        {
            var parts=text[5..^1].Split(',',StringSplitOptions.TrimEntries);
            if(parts.Length==3&&int.TryParse(parts[0],out int y)&&int.TryParse(parts[1],out int m)&&int.TryParse(parts[2],out int d))
                try{return RT.WinForms.Core.RTCalendar.Format(new DateTime(y,m,d));}catch(ArgumentOutOfRangeException){}
        }
        if(text.Length>=2&&text[0]=='"'&&text[^1]=='"')return text[1..^1].Replace("\"\"","\"",StringComparison.Ordinal);
        if(decimal.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out var number))return number.ToString(CultureInfo.CurrentCulture);
        return text;
    }
    private static string ExcelQuoted(string value)=>string.Concat("\"",value.Replace("\"","\"\"",StringComparison.Ordinal),"\"");

    private static XElement ValidationXml(RTCellAddress address,RTSpreadsheetValidation rule)
    {
        string type=rule.Kind switch{
            RTSpreadsheetValidationKind.WholeNumber=>"whole",
            RTSpreadsheetValidationKind.Decimal=>"decimal",
            RTSpreadsheetValidationKind.Date=>"date",
            RTSpreadsheetValidationKind.Time=>"time",
            RTSpreadsheetValidationKind.TextLength=>"textLength",
            RTSpreadsheetValidationKind.List=>"list",
            _=>"none"};
        var element=new XElement(Main+"dataValidation",new XAttribute("type",type),new XAttribute("sqref",address.ToString()),new XAttribute("allowBlank",rule.AllowBlank?1:0));
        if(!string.IsNullOrWhiteSpace(rule.ErrorMessage)){element.SetAttributeValue("showErrorMessage",1);element.SetAttributeValue("error",rule.ErrorMessage);}
        if(rule.Kind==RTSpreadsheetValidationKind.List)
        {
            var values=rule.AllowedValues??Array.Empty<string>();
            if(values.Any(x=>x.Contains(',')||x.Contains('\r')||x.Contains('\n')))throw new InvalidOperationException("XLSX inline list validation cannot preserve values containing commas or line breaks. Use a range-backed Excel validation source instead.");
            string joined=string.Join(",",values);if(joined.Length>255)throw new InvalidOperationException("XLSX inline list validation exceeds Excel's 255-character limit.");
            joined=joined.Replace("\"","\"\"",StringComparison.Ordinal);
            element.Add(new XElement(Main+"formula1","\""+joined+"\""));return element;
        }
        string? min=ValidationBound(rule,true),max=ValidationBound(rule,false);
        if(min is not null&&max is not null){element.SetAttributeValue("operator","between");element.Add(new XElement(Main+"formula1",min),new XElement(Main+"formula2",max));}
        else if(min is not null){element.SetAttributeValue("operator","greaterThanOrEqual");element.Add(new XElement(Main+"formula1",min));}
        else if(max is not null){element.SetAttributeValue("operator","lessThanOrEqual");element.Add(new XElement(Main+"formula1",max));}
        return element;
    }

    private static string? ValidationBound(RTSpreadsheetValidation rule,bool minimum)
    {
        if(rule.Kind==RTSpreadsheetValidationKind.Date)
        {
            var date=minimum?rule.MinimumDate:rule.MaximumDate;return date is null?null:ExcelSerial(date.Value).ToString("R",CultureInfo.InvariantCulture);
        }
        var number=minimum?rule.Minimum:rule.Maximum;if(number is null)return null;
        if(rule.Kind==RTSpreadsheetValidationKind.Time)return ((double)number.Value/(24d*60d)).ToString("R",CultureInfo.InvariantCulture);
        return number.Value.ToString(CultureInfo.InvariantCulture);
    }

    private static bool TryReadValidation(XElement element,out RTSpreadsheetValidation rule)
    {
        rule=new();string type=(string?)element.Attribute("type")??"none";
        var kind=type switch{
            "whole"=>RTSpreadsheetValidationKind.WholeNumber,
            "decimal"=>RTSpreadsheetValidationKind.Decimal,
            "date"=>RTSpreadsheetValidationKind.Date,
            "time"=>RTSpreadsheetValidationKind.Time,
            "textLength"=>RTSpreadsheetValidationKind.TextLength,
            "list"=>RTSpreadsheetValidationKind.List,
            _=>RTSpreadsheetValidationKind.Any};
        if(kind==RTSpreadsheetValidationKind.Any)return false;
        bool allowBlank=(string?)element.Attribute("allowBlank") is "1" or "true" or "TRUE";
        string? error=(string?)element.Attribute("error");string? f1=element.Element(Main+"formula1")?.Value,f2=element.Element(Main+"formula2")?.Value;
        string op=(string?)element.Attribute("operator")??"between";
        if(kind==RTSpreadsheetValidationKind.List)
        {
            string content=(f1??"").Trim();if(content.Length>=2&&content[0]=='"'&&content[^1]=='"')content=content[1..^1];
            var list=content.Length==0?Array.Empty<string>():content.Replace("\"\"","\"",StringComparison.Ordinal).Split(',').Select(x=>x.Trim()).ToArray();
            rule=new(kind,AllowedValues:list,AllowBlank:allowBlank,ErrorMessage:error);return true;
        }
        decimal? min=null,max=null;DateTime? minDate=null,maxDate=null;
        if(kind==RTSpreadsheetValidationKind.Date)
        {
            if(TryExcelDate(f1,out var d1)){if(op=="lessThanOrEqual")maxDate=d1;else minDate=d1;}
            if(TryExcelDate(f2,out var d2))maxDate=d2;
            if(op=="greaterThanOrEqual")maxDate=null;
        }
        else
        {
            decimal? n1=ValidationNumber(f1,kind),n2=ValidationNumber(f2,kind);
            if(op=="lessThanOrEqual")max=n1;else min=n1;if(n2 is not null)max=n2;if(op=="greaterThanOrEqual")max=null;
        }
        rule=new(kind,min,max,minDate,maxDate,null,allowBlank,error);return true;
    }

    private static decimal? ValidationNumber(string? text,RTSpreadsheetValidationKind kind)
    {
        if(!decimal.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out var number))return null;
        return kind==RTSpreadsheetValidationKind.Time?number*24m*60m:number;
    }
    private static bool TryExcelDate(string? text,out DateTime date)
    {
        date=default;if(!double.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out var serial))return false;
        try{date=FromExcelSerial(serial);return true;}catch(ArgumentException){return false;}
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

    private static void WriteWorksheetRelationshipsAndNotes(ZipArchive zip,int sheetIndex,RTSpreadsheetControl sheet)
    {
        var metadata=sheet.Model.StoredMetadata().ToArray();
        var links=metadata.Where(x=>!string.IsNullOrWhiteSpace(x.Hyperlink)).ToArray();
        var notes=metadata.Where(x=>!string.IsNullOrWhiteSpace(x.Note)).ToArray();
        if(links.Length==0&&notes.Length==0)return;

        var root=new XElement(PackageRel+"Relationships");
        int relation=1;
        foreach(var link in links)
            root.Add(new XElement(PackageRel+"Relationship",new XAttribute("Id",$"rId{relation++}"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink"),new XAttribute("Target",link.Hyperlink!),new XAttribute("TargetMode","External")));
        if(notes.Length>0)
        {
            root.Add(new XElement(PackageRel+"Relationship",new XAttribute("Id",$"rId{relation++}"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/comments"),new XAttribute("Target",$"../comments{sheetIndex}.xml")));
            root.Add(new XElement(PackageRel+"Relationship",new XAttribute("Id",$"rId{relation}"),new XAttribute("Type","http://schemas.openxmlformats.org/officeDocument/2006/relationships/vmlDrawing"),new XAttribute("Target",$"../drawings/vmlDrawing{sheetIndex}.vml")));
            WriteXml(zip,$"xl/comments{sheetIndex}.xml",CommentsXml(notes));
            WriteVml(zip,$"xl/drawings/vmlDrawing{sheetIndex}.vml",NotesVml(notes));
        }
        WriteXml(zip,$"xl/worksheets/_rels/sheet{sheetIndex}.xml.rels",new XDocument(new XDeclaration("1.0","UTF-8","yes"),root));
    }

    private static XDocument CommentsXml(IReadOnlyList<(RTCellAddress Address,string? Note,string? Hyperlink)> notes)
    {
        var list=new XElement(Main+"commentList");
        foreach(var item in notes)
            list.Add(new XElement(Main+"comment",new XAttribute("ref",item.Address.ToString()),new XAttribute("authorId",0),
                new XElement(Main+"text",new XElement(Main+"t",new XAttribute(XNamespace.Xml+"space","preserve"),item.Note!))));
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),
            new XElement(Main+"comments",new XElement(Main+"authors",new XElement(Main+"author","RT WinForms")),list));
    }

    private static XDocument NotesVml(IReadOnlyList<(RTCellAddress Address,string? Note,string? Hyperlink)> notes)
    {
        XNamespace v="urn:schemas-microsoft-com:vml",o="urn:schemas-microsoft-com:office:office",x="urn:schemas-microsoft-com:office:excel";
        var root=new XElement("xml",new XAttribute(XNamespace.Xmlns+"v",v),new XAttribute(XNamespace.Xmlns+"o",o),new XAttribute(XNamespace.Xmlns+"x",x));
        root.Add(new XElement(o+"shapelayout",new XAttribute(v+"ext","edit"),new XElement(o+"idmap",new XAttribute(v+"ext","edit"),new XAttribute("data","1"))));
        root.Add(new XElement(v+"shapetype",new XAttribute("id","_x0000_t202"),new XAttribute("coordsize","21600,21600"),new XAttribute(o+"spt","202"),new XAttribute("path","m,l,21600r21600,l21600,xe"),
            new XElement(v+"stroke",new XAttribute("joinstyle","miter")),new XElement(v+"path",new XAttribute("gradientshapeok","t"),new XAttribute(o+"connecttype","rect"))));
        for(int i=0;i<notes.Count;i++)
        {
            var a=notes[i].Address;int col=a.Column,row=a.Row;
            string anchor=$"{col+1}, 15, {row}, 2, {col+4}, 15, {row+4}, 4";
            root.Add(new XElement(v+"shape",new XAttribute("id",$"_x0000_s{1025+i}"),new XAttribute("type","#_x0000_t202"),
                new XAttribute("style","position:absolute;margin-left:80pt;margin-top:5pt;width:108pt;height:59pt;z-index:1;visibility:hidden"),
                new XAttribute("fillcolor","#ffffe1"),new XAttribute(o+"insetmode","auto"),
                new XElement(v+"fill",new XAttribute("color2","#ffffe1")),
                new XElement(v+"shadow",new XAttribute("on","t"),new XAttribute("color","black"),new XAttribute("obscured","t")),
                new XElement(v+"path",new XAttribute(o+"connecttype","none")),
                new XElement(v+"textbox",new XAttribute("style","mso-direction-alt:auto"),new XElement("div",new XAttribute("style","text-align:left"))),
                new XElement(x+"ClientData",new XAttribute("ObjectType","Note"),new XElement(x+"MoveWithCells"),new XElement(x+"SizeWithCells"),
                    new XElement(x+"Anchor",anchor),new XElement(x+"AutoFill","False"),new XElement(x+"Row",row),new XElement(x+"Column",col))));
        }
        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),root);
    }

    private static void WriteVml(ZipArchive zip,string path,XDocument doc)
    {
        var entry=zip.CreateEntry(path,CompressionLevel.Optimal);using var stream=entry.Open();
        using var writer=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=false,CloseOutput=false,OmitXmlDeclaration=false});doc.Save(writer);
    }

    private sealed record WorksheetRelationships(IReadOnlyDictionary<string,string> Hyperlinks,string? CommentsTarget);

    private static WorksheetRelationships ReadWorksheetRelationships(ZipArchive zip,string worksheetPath)
    {
        int slash=worksheetPath.LastIndexOf('/');string folder=slash>=0?worksheetPath[..slash]:"xl/worksheets";string file=slash>=0?worksheetPath[(slash+1)..]:worksheetPath;
        var entry=zip.GetEntry(folder+"/_rels/"+file+".rels");if(entry is null)return new(new Dictionary<string,string>(),null);
        var doc=Load(entry);var hyperlinks=new Dictionary<string,string>(StringComparer.Ordinal);string? comments=null;
        foreach(var relation in doc.Root?.Elements(PackageRel+"Relationship")??Enumerable.Empty<XElement>())
        {
            string id=(string?)relation.Attribute("Id")??"",type=(string?)relation.Attribute("Type")??"",target=(string?)relation.Attribute("Target")??"";
            if(type.EndsWith("/hyperlink",StringComparison.Ordinal)&&id.Length>0)hyperlinks[id]=target;
            else if(type.EndsWith("/comments",StringComparison.Ordinal))comments=target;
        }
        return new(hyperlinks,comments);
    }

    private static void ReadWorksheetNotes(ZipArchive zip,string worksheetPath,string? commentsTarget,RTSpreadsheetControl sheet)
    {
        if(string.IsNullOrWhiteSpace(commentsTarget))return;
        string path=ResolvePartPath(worksheetPath,commentsTarget);var entry=zip.GetEntry(path);if(entry is null)return;
        var doc=Load(entry);
        foreach(var comment in doc.Descendants(Main+"comment"))
        {
            string? reference=(string?)comment.Attribute("ref");if(reference is null||!RTCellAddress.TryParse(reference,out var address))continue;
            string text=string.Concat(comment.Descendants(Main+"t").Select(x=>x.Value));sheet.Model.SetNote(address,text);
        }
    }

    private static string ResolvePartPath(string basePart,string target)
    {
        var parts=basePart.Replace('\\','/').Split('/').ToList();if(parts.Count>0)parts.RemoveAt(parts.Count-1);
        foreach(var segment in target.Replace('\\','/').Split('/',StringSplitOptions.RemoveEmptyEntries))
        {
            if(segment==".")continue;if(segment==".."){if(parts.Count>0)parts.RemoveAt(parts.Count-1);}else parts.Add(segment);
        }
        return string.Join("/",parts);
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
