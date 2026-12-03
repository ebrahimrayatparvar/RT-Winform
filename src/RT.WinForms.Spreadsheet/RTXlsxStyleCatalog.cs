using System.Globalization;
using System.Xml.Linq;

namespace RT.WinForms.Spreadsheet;

internal sealed class RTXlsxStyleCatalog
{
    private static readonly XNamespace Main="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private readonly List<Key> entries=new();
    private readonly Dictionary<Key,int> indexes=new();
    private readonly List<RTSpreadsheetCellStyle> conditionalStyles=new();
    private readonly Dictionary<RTSpreadsheetCellStyle,int> conditionalIndexes=new();

    internal readonly record struct Key(RTSpreadsheetCellStyle? Style,bool Date);

    public RTXlsxStyleCatalog(RTWorkbookControl workbook)
    {
        Add(new(null,false));
        foreach(var sheet in workbook.Sheets)
        {
            foreach(var cell in sheet.Spreadsheet.Model.StoredCells())
            {
                bool date=cell.RawValue is DateTime or DateOnly;
                if(cell.Formula is not null)try{date=sheet.Spreadsheet.Model.GetValue(cell.Address) is DateTime or DateOnly;}catch{}
                Add(new(sheet.Spreadsheet.Model.GetStyle(cell.Address),date));
            }
            foreach(var rule in sheet.Spreadsheet.ConditionalRules)
                if(!conditionalIndexes.ContainsKey(rule.Style)){conditionalIndexes[rule.Style]=conditionalStyles.Count;conditionalStyles.Add(rule.Style);}
        }
    }

    private int Add(Key key)
    {
        if(indexes.TryGetValue(key,out int index))return index;index=entries.Count;entries.Add(key);indexes[key]=index;return index;
    }

    public int IndexOf(RTSpreadsheetCellStyle? style,bool date)=>Add(new(style,date));
    public int ConditionalStyleIndex(RTSpreadsheetCellStyle style)=>conditionalIndexes.TryGetValue(style,out var index)?index:throw new KeyNotFoundException("Conditional style is not registered.");

    public XDocument BuildXml()
    {
        var fontIds=new Dictionary<int,int>();var fillIds=new Dictionary<int,int>();
        var fonts=new List<XElement>{DefaultFont()};var fills=new List<XElement>{new(Main+"fill",new XElement(Main+"patternFill",new XAttribute("patternType","none"))),new(Main+"fill",new XElement(Main+"patternFill",new XAttribute("patternType","gray125")))};

        for(int i=1;i<entries.Count;i++)
        {
            var style=entries[i].Style;
            if(style is not null&&(style.Bold||style.Italic||style.Underline||style.ForeColorArgb is not null)){fontIds[i]=fonts.Count;fonts.Add(Font(style));}
            if(style?.BackColorArgb is int back){fillIds[i]=fills.Count;fills.Add(Fill(back));}
        }

        var customFormats=entries.Select(x=>x.Style?.NumberFormat).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal).ToArray();
        var formatIds=new Dictionary<string,int>(StringComparer.Ordinal);int nextFormat=165;
        foreach(var format in customFormats)formatIds[format!]=nextFormat++;

        var numFmts=new XElement(Main+"numFmts",new XAttribute("count",1+formatIds.Count),
            new XElement(Main+"numFmt",new XAttribute("numFmtId",164),new XAttribute("formatCode","yyyy-mm-dd hh:mm:ss")));
        foreach(var pair in formatIds)numFmts.Add(new XElement(Main+"numFmt",new XAttribute("numFmtId",pair.Value),new XAttribute("formatCode",pair.Key)));

        var cellXfs=new XElement(Main+"cellXfs",new XAttribute("count",entries.Count));
        for(int i=0;i<entries.Count;i++)
        {
            var key=entries[i];var style=key.Style;int numFmt=key.Date?164:style?.NumberFormat is string format&&formatIds.TryGetValue(format,out int id)?id:0;
            var xf=new XElement(Main+"xf",new XAttribute("numFmtId",numFmt),new XAttribute("fontId",fontIds.GetValueOrDefault(i)),new XAttribute("fillId",fillIds.GetValueOrDefault(i)),new XAttribute("borderId",0),new XAttribute("xfId",0));
            if(numFmt!=0)xf.SetAttributeValue("applyNumberFormat",1);if(fontIds.ContainsKey(i))xf.SetAttributeValue("applyFont",1);if(fillIds.ContainsKey(i))xf.SetAttributeValue("applyFill",1);
            if(style is not null)
            {
                var alignment=Alignment(style);if(alignment is not null){xf.Add(alignment);xf.SetAttributeValue("applyAlignment",1);}
                if(!style.Locked){xf.Add(new XElement(Main+"protection",new XAttribute("locked",0)));xf.SetAttributeValue("applyProtection",1);}
            }
            cellXfs.Add(xf);
        }

        return new XDocument(new XDeclaration("1.0","UTF-8","yes"),
            new XElement(Main+"styleSheet",numFmts,
                new XElement(Main+"fonts",new XAttribute("count",fonts.Count),fonts),
                new XElement(Main+"fills",new XAttribute("count",fills.Count),fills),
                new XElement(Main+"borders",new XAttribute("count",1),new XElement(Main+"border",new XElement(Main+"left"),new XElement(Main+"right"),new XElement(Main+"top"),new XElement(Main+"bottom"),new XElement(Main+"diagonal"))),
                new XElement(Main+"cellStyleXfs",new XAttribute("count",1),new XElement(Main+"xf",new XAttribute("numFmtId",0),new XAttribute("fontId",0),new XAttribute("fillId",0),new XAttribute("borderId",0))),
                cellXfs,
                new XElement(Main+"cellStyles",new XAttribute("count",1),new XElement(Main+"cellStyle",new XAttribute("name","Normal"),new XAttribute("xfId",0),new XAttribute("builtinId",0))),
                ConditionalDxfs()));
    }

    private XElement ConditionalDxfs()
    {
        var root=new XElement(Main+"dxfs",new XAttribute("count",conditionalStyles.Count));
        foreach(var style in conditionalStyles)
        {
            var dxf=new XElement(Main+"dxf");
            if(style.Bold||style.Italic||style.Underline||style.ForeColorArgb is not null)dxf.Add(DifferentialFont(style));
            if(style.BackColorArgb is int back)dxf.Add(Fill(back));
            var alignment=Alignment(style);if(alignment is not null)dxf.Add(alignment);
            root.Add(dxf);
        }
        return root;
    }

    private static XElement DifferentialFont(RTSpreadsheetCellStyle style)
    {
        var font=new XElement(Main+"font");if(style.Bold)font.Add(new XElement(Main+"b"));if(style.Italic)font.Add(new XElement(Main+"i"));if(style.Underline)font.Add(new XElement(Main+"u"));
        if(style.ForeColorArgb is int fore)font.Add(new XElement(Main+"color",new XAttribute("rgb",Argb(fore))));return font;
    }

    private static XElement DefaultFont()=>new(Main+"font",new XElement(Main+"sz",new XAttribute("val",11)),new XElement(Main+"name",new XAttribute("val","Calibri")));
    private static XElement Font(RTSpreadsheetCellStyle style)
    {
        var font=DefaultFont();if(style.Bold)font.AddFirst(new XElement(Main+"b"));if(style.Italic)font.AddFirst(new XElement(Main+"i"));if(style.Underline)font.AddFirst(new XElement(Main+"u"));
        if(style.ForeColorArgb is int fore)font.Add(new XElement(Main+"color",new XAttribute("rgb",Argb(fore))));return font;
    }
    private static XElement Fill(int argb)=>new(Main+"fill",new XElement(Main+"patternFill",new XAttribute("patternType","solid"),new XElement(Main+"fgColor",new XAttribute("rgb",Argb(argb))),new XElement(Main+"bgColor",new XAttribute("indexed",64))));
    private static string Argb(int value)=>unchecked((uint)value).ToString("X8",CultureInfo.InvariantCulture);

    private static XElement? Alignment(RTSpreadsheetCellStyle style)
    {
        string? h=style.Alignment switch{
            DataGridViewContentAlignment.BottomLeft or DataGridViewContentAlignment.MiddleLeft or DataGridViewContentAlignment.TopLeft=>"left",
            DataGridViewContentAlignment.BottomCenter or DataGridViewContentAlignment.MiddleCenter or DataGridViewContentAlignment.TopCenter=>"center",
            DataGridViewContentAlignment.BottomRight or DataGridViewContentAlignment.MiddleRight or DataGridViewContentAlignment.TopRight=>"right",_=>null};
        string? v=style.Alignment switch{
            DataGridViewContentAlignment.TopLeft or DataGridViewContentAlignment.TopCenter or DataGridViewContentAlignment.TopRight=>"top",
            DataGridViewContentAlignment.MiddleLeft or DataGridViewContentAlignment.MiddleCenter or DataGridViewContentAlignment.MiddleRight=>"center",
            DataGridViewContentAlignment.BottomLeft or DataGridViewContentAlignment.BottomCenter or DataGridViewContentAlignment.BottomRight=>"bottom",_=>null};
        if(h is null&&v is null&&!style.Wrap)return null;var result=new XElement(Main+"alignment");if(h is not null)result.SetAttributeValue("horizontal",h);if(v is not null)result.SetAttributeValue("vertical",v);if(style.Wrap)result.SetAttributeValue("wrapText",1);return result;
    }
}
