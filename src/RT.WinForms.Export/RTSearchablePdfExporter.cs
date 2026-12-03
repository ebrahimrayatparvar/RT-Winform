using System.Globalization;
using System.Text;
using RT.WinForms.Core;
using RT.WinForms.Grid;

namespace RT.WinForms.Export;

public sealed record RTSearchablePdfExportOptions(
    string Title="RT WinForms Export",
    string? FontFilePath=null,
    bool RightToLeft=false,
    bool Landscape=false,
    float Margin=36f,
    float RowHeight=22f,
    float HeaderHeight=28f,
    float TitleHeight=34f,
    float FontSize=9f,
    float HeaderFontSize=9.5f,
    float TitleFontSize=14f,
    bool AlternateRows=true);

/// <summary>
/// Searchable/selectable PDF exporter using an embedded TrueType Type0/CIDFont.
/// The host supplies a .ttf file. Raster PDF remains the high-fidelity fallback for fonts
/// that rely exclusively on OpenType GSUB shaping and do not expose Arabic presentation glyphs.
/// </summary>
public static class RTSearchablePdfExporter
{
    private sealed record FontEntry(ushort Cid,int DisplayCodePoint,int LogicalCodePoint,int Glyph,int Width);
    private sealed record Page(byte[] Content);
    private sealed class FontRegistry
    {
        private readonly RTTrueTypeFont font;
        private readonly Dictionary<int,FontEntry> byDisplay=new();
        private readonly List<FontEntry> entries=new();
        public IReadOnlyList<FontEntry> Entries=>entries;
        public RTTrueTypeFont Font=>font;
        public FontRegistry(RTTrueTypeFont font)=>this.font=font;

        public FontEntry Get(RTPdfGlyphToken token)
        {
            int display=token.DisplayCodePoint,glyph=font.GlyphIndex(display);
            if(glyph==0&&display!=token.LogicalCodePoint){display=token.LogicalCodePoint;glyph=font.GlyphIndex(display);}
            if(byDisplay.TryGetValue(display,out var existing))return existing;
            if(entries.Count>=65534)throw new InvalidOperationException("The PDF contains too many distinct glyphs for a single CID font.");
            ushort cid=checked((ushort)(entries.Count+1));int width=Math.Max(0,font.Scale1000(font.AdvanceWidth(glyph)));
            var entry=new FontEntry(cid,display,token.LogicalCodePoint,glyph,width);entries.Add(entry);byDisplay[display]=entry;return entry;
        }

        public float Width(IReadOnlyList<RTPdfGlyphToken> tokens,float size)
        {
            long sum=0;foreach(var token in tokens)sum+=Get(token).Width;return sum*size/1000f;
        }

        public string Encode(IReadOnlyList<RTPdfGlyphToken> tokens)
        {
            var b=new StringBuilder(tokens.Count*4);foreach(var token in tokens)b.Append(Get(token).Cid.ToString("X4",CultureInfo.InvariantCulture));return b.ToString();
        }
    }

    public static void WritePdf(string path,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTSearchablePdfExportOptions options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);using var stream=File.Create(path);WritePdf(stream,source,columns,options);
    }

    public static void WritePdf(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTSearchablePdfExportOptions options)
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(columns);ArgumentNullException.ThrowIfNull(options);
        if(!output.CanWrite)throw new ArgumentException("Output stream must be writable.",nameof(output));
        if(columns.Count==0)throw new ArgumentException("At least one column is required.",nameof(columns));
        if(string.IsNullOrWhiteSpace(options.FontFilePath))throw new ArgumentException("A TrueType FontFilePath is required for searchable PDF export.",nameof(options));
        if(options.Margin<0||options.RowHeight<14||options.HeaderHeight<18||options.TitleHeight<0||options.FontSize<=0||options.HeaderFontSize<=0||options.TitleFontSize<=0)throw new ArgumentOutOfRangeException(nameof(options));

        var font=RTTrueTypeFont.Load(options.FontFilePath);
        if(font.EmbeddingRestricted)throw new InvalidOperationException("The selected font declares Restricted License Embedding and cannot be embedded in a searchable PDF.");
        if(font.BitmapEmbeddingOnly)throw new InvalidOperationException("The selected font permits bitmap embedding only and cannot be used by the searchable text PDF exporter.");
        var registry=new FontRegistry(font);
        var pages=BuildPages(source,columns,options,registry);
        WriteDocument(output,pages,registry,options);
    }

    private static List<Page> BuildPages(IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTSearchablePdfExportOptions o,FontRegistry registry)
    {
        float pageWidth=o.Landscape?842f:595f,pageHeight=o.Landscape?595f:842f;
        float usableHeight=pageHeight-o.Margin*2-o.TitleHeight-o.HeaderHeight;
        int rowsPerPage=Math.Max(1,(int)Math.Floor(usableHeight/o.RowHeight));
        int pageCount=Math.Max(1,(source.RowCount+rowsPerPage-1)/rowsPerPage);
        var widths=ColumnWidths(columns,pageWidth-o.Margin*2);
        var pages=new List<Page>(pageCount);

        for(int page=0;page<pageCount;page++)
        {
            var content=new StringBuilder(16384);
            float top=o.Margin;
            DrawText(content,o.Title,o.Margin,TopToBaseline(pageHeight,top,o.TitleHeight,o.TitleFontSize),pageWidth-o.Margin*2,o.TitleFontSize,o.RightToLeft,registry);
            string pageText=(page+1).ToString(CultureInfo.InvariantCulture)+" / "+pageCount.ToString(CultureInfo.InvariantCulture);
            DrawText(content,pageText,o.Margin,TopToBaseline(pageHeight,top,o.TitleHeight,o.FontSize),pageWidth-o.Margin*2,o.FontSize,false,registry,alignRight:true);
            top+=o.TitleHeight;

            float cursor=o.RightToLeft?pageWidth-o.Margin:o.Margin;
            for(int col=0;col<columns.Count;col++)
            {
                float width=widths[col],left=o.RightToLeft?cursor-width:cursor;
                FillRect(content,left,TopToY(pageHeight,top,o.HeaderHeight),width,o.HeaderHeight,.94f,.93f,.98f);
                StrokeRect(content,left,TopToY(pageHeight,top,o.HeaderHeight),width,o.HeaderHeight,.80f,.81f,.86f);
                DrawText(content,columns[col].Caption,left+5,TopToBaseline(pageHeight,top,o.HeaderHeight,o.HeaderFontSize),Math.Max(1,width-10),o.HeaderFontSize,o.RightToLeft,registry);
                cursor=o.RightToLeft?left:cursor+width;
            }
            top+=o.HeaderHeight;

            int start=page*rowsPerPage,end=Math.Min(source.RowCount,start+rowsPerPage);
            for(int row=start;row<end;row++)
            {
                cursor=o.RightToLeft?pageWidth-o.Margin:o.Margin;
                for(int col=0;col<columns.Count;col++)
                {
                    float width=widths[col],left=o.RightToLeft?cursor-width:cursor,y=TopToY(pageHeight,top,o.RowHeight);
                    if(o.AlternateRows&&((row-start)&1)==1)FillRect(content,left,y,width,o.RowHeight,.975f,.977f,.99f);
                    StrokeRect(content,left,y,width,o.RowHeight,.84f,.85f,.89f);
                    object? value=source.GetValue(row,columns[col].Key);string text=Display(value);
                    bool numeric=IsNumeric(value);DrawText(content,text,left+5,TopToBaseline(pageHeight,top,o.RowHeight,o.FontSize),Math.Max(1,width-10),o.FontSize,o.RightToLeft,registry,alignRight:numeric&&!o.RightToLeft);
                    cursor=o.RightToLeft?left:cursor+width;
                }
                top+=o.RowHeight;
            }
            pages.Add(new Page(Encoding.ASCII.GetBytes(content.ToString())));
        }
        return pages;
    }

    private static void DrawText(StringBuilder content,string text,float x,float baseline,float maxWidth,float fontSize,bool rtl,FontRegistry registry,bool alignRight=false)
    {
        if(string.IsNullOrEmpty(text)||maxWidth<=1)return;
        var tokens=RTArabicTextShaper.Shape(text,rtl,registry.Font).ToList();
        tokens=Fit(tokens,maxWidth,fontSize,rtl,registry);
        if(tokens.Count==0)return;
        float width=registry.Width(tokens,fontSize);
        float tx=(rtl||alignRight)?x+maxWidth-width:x;
        string encoded=registry.Encode(tokens),actual=Utf16Hex(text);
        content.Append("/Span << /ActualText <").Append(actual).Append("> >> BDC\nBT /F1 ")
            .Append(F(fontSize)).Append(" Tf 1 0 0 1 ").Append(F(tx)).Append(' ').Append(F(baseline))
            .Append(" Tm <").Append(encoded).Append("> Tj ET\nEMC\n");
    }

    private static List<RTPdfGlyphToken> Fit(List<RTPdfGlyphToken> tokens,float maxWidth,float fontSize,bool rtl,FontRegistry registry)
    {
        if(registry.Width(tokens,fontSize)<=maxWidth)return tokens;
        var ellipsis=RTArabicTextShaper.Shape("…",false,registry.Font).ToList();
        if(registry.Width(ellipsis,fontSize)>maxWidth)ellipsis=RTArabicTextShaper.Shape("...",false,registry.Font).ToList();
        float target=Math.Max(0,maxWidth-registry.Width(ellipsis,fontSize));var kept=new List<RTPdfGlyphToken>();
        if(rtl)
        {
            for(int i=tokens.Count-1;i>=0;i--){kept.Insert(0,tokens[i]);if(registry.Width(kept,fontSize)>target){kept.RemoveAt(0);break;}}
            ellipsis.AddRange(kept);return ellipsis;
        }
        foreach(var token in tokens){kept.Add(token);if(registry.Width(kept,fontSize)>target){kept.RemoveAt(kept.Count-1);break;}}
        kept.AddRange(ellipsis);return kept;
    }

    private static void WriteDocument(Stream output,IReadOnlyList<Page> pages,FontRegistry registry,RTSearchablePdfExportOptions o)
    {
        using var writer=new BinaryWriter(output,new UTF8Encoding(false),true);
        void A(string text)=>writer.Write(Encoding.ASCII.GetBytes(text));
        int firstPageId=9,totalObjects=8+pages.Count*2;var offsets=new long[totalObjects+1];
        void Obj(int id,Action body){offsets[id]=output.Position;A(id.ToString(CultureInfo.InvariantCulture)+" 0 obj\n");body();A("\nendobj\n");}
        A("%PDF-1.7\n%RTWF\n");

        Obj(1,()=>A("<< /Type /Catalog /Pages 2 0 R >>"));
        string kids=string.Join(" ",Enumerable.Range(0,pages.Count).Select(i=>(firstPageId+i*2).ToString(CultureInfo.InvariantCulture)+" 0 R"));
        Obj(2,()=>A("<< /Type /Pages /Count "+pages.Count.ToString(CultureInfo.InvariantCulture)+" /Kids ["+kids+"] >>"));
        Obj(3,()=>A("<< /Type /Font /Subtype /Type0 /BaseFont /RTEmbeddedFont /Encoding /Identity-H /DescendantFonts [4 0 R] /ToUnicode 8 0 R >>"));

        string widths=string.Join(" ",registry.Entries.Select(e=>e.Width.ToString(CultureInfo.InvariantCulture)));
        Obj(4,()=>A("<< /Type /Font /Subtype /CIDFontType2 /BaseFont /RTEmbeddedFont /CIDSystemInfo << /Registry (Adobe) /Ordering (Identity) /Supplement 0 >> /FontDescriptor 5 0 R /DW 1000 /W [1 ["+widths+"]] /CIDToGIDMap 7 0 R >>"));

        var font=registry.Font;
        Obj(5,()=>A("<< /Type /FontDescriptor /FontName /RTEmbeddedFont /Flags 32 /FontBBox ["+
            font.Scale1000(font.XMin)+" "+font.Scale1000(font.YMin)+" "+font.Scale1000(font.XMax)+" "+font.Scale1000(font.YMax)+
            "] /ItalicAngle 0 /Ascent "+font.Scale1000(font.Ascent)+" /Descent "+font.Scale1000(font.Descent)+
            " /CapHeight "+font.Scale1000(font.Ascent)+" /StemV 80 /FontFile2 6 0 R >>"));

        byte[] fontBytes=font.Bytes.ToArray();
        Obj(6,()=>{A("<< /Length "+fontBytes.Length.ToString(CultureInfo.InvariantCulture)+" /Length1 "+fontBytes.Length.ToString(CultureInfo.InvariantCulture)+" >>\nstream\n");writer.Write(fontBytes);A("\nendstream");});

        byte[] cidMap=BuildCidMap(registry.Entries);
        Obj(7,()=>{A("<< /Length "+cidMap.Length.ToString(CultureInfo.InvariantCulture)+" >>\nstream\n");writer.Write(cidMap);A("\nendstream");});

        byte[] toUnicode=Encoding.ASCII.GetBytes(BuildToUnicode(registry.Entries));
        Obj(8,()=>{A("<< /Length "+toUnicode.Length.ToString(CultureInfo.InvariantCulture)+" >>\nstream\n");writer.Write(toUnicode);A("\nendstream");});

        float pageW=o.Landscape?842f:595f,pageH=o.Landscape?595f:842f;
        for(int i=0;i<pages.Count;i++)
        {
            int pageId=firstPageId+i*2,contentId=pageId+1;var page=pages[i];
            Obj(pageId,()=>A("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "+F(pageW)+" "+F(pageH)+"] /Resources << /Font << /F1 3 0 R >> >> /Contents "+contentId+" 0 R >>"));
            Obj(contentId,()=>{A("<< /Length "+page.Content.Length.ToString(CultureInfo.InvariantCulture)+" >>\nstream\n");writer.Write(page.Content);A("\nendstream");});
        }

        long xref=output.Position;A("xref\n0 "+(totalObjects+1).ToString(CultureInfo.InvariantCulture)+"\n0000000000 65535 f \n");
        for(int i=1;i<=totalObjects;i++)A(offsets[i].ToString("0000000000",CultureInfo.InvariantCulture)+" 00000 n \n");
        A("trailer\n<< /Size "+(totalObjects+1).ToString(CultureInfo.InvariantCulture)+" /Root 1 0 R >>\nstartxref\n"+xref.ToString(CultureInfo.InvariantCulture)+"\n%%EOF");
    }

    private static byte[] BuildCidMap(IReadOnlyList<FontEntry> entries)
    {
        int max=entries.Count==0?0:entries.Max(x=>(int)x.Cid);var bytes=new byte[(max+1)*2];
        foreach(var entry in entries){bytes[entry.Cid*2]=(byte)(entry.Glyph>>8);bytes[entry.Cid*2+1]=(byte)entry.Glyph;}return bytes;
    }

    private static string BuildToUnicode(IReadOnlyList<FontEntry> entries)
    {
        var b=new StringBuilder();b.Append("/CIDInit /ProcSet findresource begin\n12 dict begin\nbegincmap\n/CIDSystemInfo << /Registry (Adobe) /Ordering (UCS) /Supplement 0 >> def\n/CMapName /RTToUnicode def\n/CMapType 2 def\n1 begincodespacerange\n<0000> <FFFF>\nendcodespacerange\n");
        for(int offset=0;offset<entries.Count;offset+=100)
        {
            var chunk=entries.Skip(offset).Take(100).ToArray();b.Append(chunk.Length).Append(" beginbfchar\n");
            foreach(var entry in chunk)b.Append('<').Append(entry.Cid.ToString("X4",CultureInfo.InvariantCulture)).Append("> <").Append(Utf16HexNoBom(char.ConvertFromUtf32(entry.LogicalCodePoint))).Append(">\n");
            b.Append("endbfchar\n");
        }
        b.Append("endcmap\nCMapName currentdict /CMap defineresource pop\nend\nend\n");return b.ToString();
    }

    private static float[] ColumnWidths(IReadOnlyList<RTGridColumn> columns,float total)
    {
        double weights=columns.Sum(c=>(double)Math.Max(20,c.Width));var result=new float[columns.Count];float used=0;
        for(int i=0;i<columns.Count;i++){result[i]=i==columns.Count-1?Math.Max(1,total-used):(float)(total*Math.Max(20,columns[i].Width)/Math.Max(1,weights));used+=result[i];}return result;
    }

    private static void FillRect(StringBuilder b,float x,float y,float w,float h,float r,float g,float bl)
        =>b.Append(F(r)).Append(' ').Append(F(g)).Append(' ').Append(F(bl)).Append(" rg ").Append(F(x)).Append(' ').Append(F(y)).Append(' ').Append(F(w)).Append(' ').Append(F(h)).Append(" re f\n");
    private static void StrokeRect(StringBuilder b,float x,float y,float w,float h,float r,float g,float bl)
        =>b.Append(F(r)).Append(' ').Append(F(g)).Append(' ').Append(F(bl)).Append(" RG 0.5 w ").Append(F(x)).Append(' ').Append(F(y)).Append(' ').Append(F(w)).Append(' ').Append(F(h)).Append(" re S\n");
    private static float TopToY(float pageHeight,float top,float height)=>pageHeight-top-height;
    private static float TopToBaseline(float pageHeight,float top,float height,float size)=>pageHeight-top-height/2f-size*.34f;
    private static string F(float value)=>value.ToString("0.###",CultureInfo.InvariantCulture);
    private static bool IsNumeric(object? value)=>value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
    private static string Display(object? value)=>value switch
    {
        null=>string.Empty,
        DateTime d=>RTCalendar.Format(d),
        DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),
        IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??string.Empty,
        _=>Convert.ToString(value,CultureInfo.CurrentCulture)??string.Empty
    };
    private static string Utf16Hex(string text)=>"FEFF"+Utf16HexNoBom(text);
    private static string Utf16HexNoBom(string text)
    {
        byte[] bytes=Encoding.BigEndianUnicode.GetBytes(text);var b=new StringBuilder(bytes.Length*2);foreach(byte value in bytes)b.Append(value.ToString("X2",CultureInfo.InvariantCulture));return b.ToString();
    }
}
