using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;

namespace RT.WinForms.Spreadsheet;

internal sealed record RTXlsxImportedStyle(bool IsDate,RTSpreadsheetCellStyle? Style);

internal static class RTXlsxStyleReader
{
    private static readonly XNamespace Main="http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    public static IReadOnlyDictionary<int,RTXlsxImportedStyle> Read(ZipArchive zip)
    {
        var result=new Dictionary<int,RTXlsxImportedStyle>();var entry=zip.GetEntry("xl/styles.xml");if(entry is null)return result;
        XDocument doc;using(var stream=entry.Open())doc=XDocument.Load(stream);
        var root=doc.Root;if(root is null)return result;
        var custom=root.Element(Main+"numFmts")?.Elements(Main+"numFmt").ToDictionary(x=>(int?)x.Attribute("numFmtId")??-1,x=>(string?)x.Attribute("formatCode")??"")??new();
        var fonts=root.Element(Main+"fonts")?.Elements(Main+"font").ToArray()??Array.Empty<XElement>();
        var fills=root.Element(Main+"fills")?.Elements(Main+"fill").ToArray()??Array.Empty<XElement>();
        var xfs=root.Element(Main+"cellXfs")?.Elements(Main+"xf").ToArray()??Array.Empty<XElement>();

        for(int i=0;i<xfs.Length;i++)
        {
            var xf=xfs[i];int numFmt=(int?)xf.Attribute("numFmtId")??0;string? code=custom.TryGetValue(numFmt,out var customCode)?customCode:null;bool date=IsDateFormat(numFmt,code);
            int fontId=(int?)xf.Attribute("fontId")??0,fillId=(int?)xf.Attribute("fillId")??0;
            bool bold=false,italic=false,underline=false;int? fore=null,back=null;
            if(fontId>=0&&fontId<fonts.Length)
            {
                var font=fonts[fontId];bold=font.Element(Main+"b") is not null;italic=font.Element(Main+"i") is not null;underline=font.Element(Main+"u") is not null;
                fore=ReadRgb(font.Element(Main+"color")?.Attribute("rgb")?.Value);
            }
            if(fillId>=0&&fillId<fills.Length)
            {
                var pattern=fills[fillId].Element(Main+"patternFill");if((string?)pattern?.Attribute("patternType")=="solid")back=ReadRgb(pattern.Element(Main+"fgColor")?.Attribute("rgb")?.Value);
            }
            var alignment=xf.Element(Main+"alignment");var cellAlignment=ReadAlignment((string?)alignment?.Attribute("horizontal"),(string?)alignment?.Attribute("vertical"));
            bool wrap=(bool?)alignment?.Attribute("wrapText")??false;
            bool locked=!((string?)xf.Element(Main+"protection")?.Attribute("locked")=="0");
            string? numberFormat=!date&&numFmt>=164?code:null;
            bool any=bold||italic||underline||fore is not null||back is not null||cellAlignment!=DataGridViewContentAlignment.NotSet||wrap||numberFormat is not null||!locked;
            result[i]=new(date,any?new RTSpreadsheetCellStyle(fore,back,bold,italic,underline,cellAlignment,wrap,numberFormat,locked):null);
        }
        return result;
    }

    private static int? ReadRgb(string? text)
    {
        if(string.IsNullOrWhiteSpace(text))return null;text=text.Trim();
        if(text.Length==6)text="FF"+text;if(text.Length!=8||!uint.TryParse(text,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out var argb))return null;
        return unchecked((int)argb);
    }

    private static DataGridViewContentAlignment ReadAlignment(string? horizontal,string? vertical)
    {
        return (horizontal?.ToLowerInvariant(),vertical?.ToLowerInvariant()) switch{
            ("left","top")=>DataGridViewContentAlignment.TopLeft,("center","top")=>DataGridViewContentAlignment.TopCenter,("right","top")=>DataGridViewContentAlignment.TopRight,
            ("left","bottom")=>DataGridViewContentAlignment.BottomLeft,("center","bottom")=>DataGridViewContentAlignment.BottomCenter,("right","bottom")=>DataGridViewContentAlignment.BottomRight,
            ("left",_)=>DataGridViewContentAlignment.MiddleLeft,("center",_)=>DataGridViewContentAlignment.MiddleCenter,("right",_)=>DataGridViewContentAlignment.MiddleRight,
            (_, "top")=>DataGridViewContentAlignment.TopLeft,(_, "bottom")=>DataGridViewContentAlignment.BottomLeft,_=>DataGridViewContentAlignment.NotSet};
    }

    private static bool IsDateFormat(int id,string? code)
    {
        if(id is >=14 and <=22 or >=45 and <=47)return true;if(string.IsNullOrEmpty(code))return false;
        string cleaned=code.Replace("\\","").Replace("\"","").ToLowerInvariant();return cleaned.Contains('y')||cleaned.Contains('d')||cleaned.Contains("hh")||cleaned.Contains("ss");
    }
    public static IReadOnlyList<RTSpreadsheetCellStyle> ReadDifferentialStyles(ZipArchive zip)
    {
        var entry=zip.GetEntry("xl/styles.xml");if(entry is null)return Array.Empty<RTSpreadsheetCellStyle>();
        XDocument doc;using(var stream=entry.Open())doc=XDocument.Load(stream);
        var dxfs=doc.Root?.Element(Main+"dxfs")?.Elements(Main+"dxf").ToArray()??Array.Empty<XElement>();
        var result=new List<RTSpreadsheetCellStyle>(dxfs.Length);
        foreach(var dxf in dxfs)
        {
            var font=dxf.Element(Main+"font");bool bold=font?.Element(Main+"b") is not null,italic=font?.Element(Main+"i") is not null,underline=font?.Element(Main+"u") is not null;
            int? fore=ReadRgb(font?.Element(Main+"color")?.Attribute("rgb")?.Value),back=null;
            var pattern=dxf.Element(Main+"fill")?.Element(Main+"patternFill");if((string?)pattern?.Attribute("patternType")=="solid")back=ReadRgb(pattern.Element(Main+"fgColor")?.Attribute("rgb")?.Value);
            var alignment=dxf.Element(Main+"alignment");var cellAlignment=ReadAlignment((string?)alignment?.Attribute("horizontal"),(string?)alignment?.Attribute("vertical"));
            bool wrap=(bool?)alignment?.Attribute("wrapText")??false;
            result.Add(new RTSpreadsheetCellStyle(fore,back,bold,italic,underline,cellAlignment,wrap));
        }
        return result;
    }

}
