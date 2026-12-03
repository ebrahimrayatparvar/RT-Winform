using System.Drawing.Imaging;
using System.Globalization;
using System.Text;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Export;
public sealed record RTPdfExportOptions(
    string Title="RT WinForms Export",
    bool RightToLeft=false,
    int RasterWidth=1240,
    int RasterHeight=1754,
    int Margin=56,
    int HeaderHeight=56,
    int RowHeight=42,
    long JpegQuality=88);
public static class RTPdfExporter
{
    public static void WritePdf(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTPdfExportOptions? options=null)
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(columns);
        options??=new();
        if(columns.Count==0)throw new ArgumentException("At least one column is required.",nameof(columns));
        if(options.RasterWidth<320||options.RasterHeight<320||options.Margin<0||options.RowHeight<18||options.HeaderHeight<24||options.JpegQuality is <1 or >100)throw new ArgumentOutOfRangeException(nameof(options));
        int titleHeight=64;
        int available=options.RasterHeight-options.Margin*2-titleHeight-options.HeaderHeight;
        int rowsPerPage=Math.Max(1,available/options.RowHeight);
        int pageCount=Math.Max(1,(source.RowCount+rowsPerPage-1)/rowsPerPage);
        var pages=new List<byte[]>(pageCount);
        for(int page=0;page<pageCount;page++)pages.Add(RenderPage(source,columns,options,page,rowsPerPage,pageCount));
        WriteDocument(output,pages,595,842,options.RasterWidth,options.RasterHeight);
    }
    private static byte[] RenderPage(IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTPdfExportOptions o,int page,int rowsPerPage,int pageCount)
    {
        using var bitmap=new Bitmap(o.RasterWidth,o.RasterHeight,PixelFormat.Format24bppRgb);
        using var g=Graphics.FromImage(bitmap);
        g.Clear(Color.White);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        using var titleFont=new Font(FontFamily.GenericSansSerif,19,FontStyle.Bold,GraphicsUnit.Pixel);
        using var headerFont=new Font(FontFamily.GenericSansSerif,14,FontStyle.Bold,GraphicsUnit.Pixel);
        using var cellFont=new Font(FontFamily.GenericSansSerif,13,FontStyle.Regular,GraphicsUnit.Pixel);
        using var border=new Pen(Color.FromArgb(215,219,234));
        using var headerBrush=new SolidBrush(Color.FromArgb(237,233,252));
        using var alternateBrush=new SolidBrush(Color.FromArgb(248,249,253));
        using var textBrush=new SolidBrush(Color.FromArgb(45,52,75));
        var titleRect=new Rectangle(o.Margin,o.Margin,o.RasterWidth-o.Margin*2,48);
        using var nearFormat=Format(o.RightToLeft,StringAlignment.Near);
        using var farFormat=Format(o.RightToLeft,StringAlignment.Far);
        using var pageFormat=Format(false,StringAlignment.Far);
        g.DrawString(o.Title,titleFont,textBrush,titleRect,nearFormat);
        string pageText=(page+1).ToString(CultureInfo.InvariantCulture)+" / "+pageCount.ToString(CultureInfo.InvariantCulture);
        g.DrawString(pageText,cellFont,textBrush,titleRect,pageFormat);
        int y=o.Margin+64;int tableWidth=o.RasterWidth-o.Margin*2;
        var widths=CalculateWidths(columns,tableWidth);
        int x=o.RightToLeft?o.RasterWidth-o.Margin:o.Margin;
        for(int c=0;c<columns.Count;c++)
        {
            int w=widths[c];int left=o.RightToLeft?x-w:x;
            var rect=new Rectangle(left,y,w,o.HeaderHeight);g.FillRectangle(headerBrush,rect);g.DrawRectangle(border,rect);
            var inner=Rectangle.Inflate(rect,-8,-4);g.DrawString(columns[c].Caption,headerFont,textBrush,inner,nearFormat);
            x=o.RightToLeft?left:x+w;
        }
        int start=page*rowsPerPage,end=Math.Min(source.RowCount,start+rowsPerPage);y+=o.HeaderHeight;
        for(int row=start;row<end;row++,y+=o.RowHeight)
        {
            x=o.RightToLeft?o.RasterWidth-o.Margin:o.Margin;
            for(int c=0;c<columns.Count;c++)
            {
                int w=widths[c];int left=o.RightToLeft?x-w:x;var rect=new Rectangle(left,y,w,o.RowHeight);
                if(((row-start)&1)==1)g.FillRectangle(alternateBrush,rect);g.DrawRectangle(border,rect);
                var value=source.GetValue(row,columns[c].Key);string text=Display(value);
                var align=IsNumeric(value)?StringAlignment.Far:StringAlignment.Near;
                var inner=Rectangle.Inflate(rect,-8,-4);g.DrawString(text,cellFont,textBrush,inner,align==StringAlignment.Far?farFormat:nearFormat);
                x=o.RightToLeft?left:x+w;
            }
        }
        using var stream=new MemoryStream();
        var encoder=ImageCodecInfo.GetImageEncoders().First(x=>x.FormatID==ImageFormat.Jpeg.Guid);
        using var ep=new EncoderParameters(1);ep.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,o.JpegQuality);
        bitmap.Save(stream,encoder,ep);return stream.ToArray();
    }
    private static int[] CalculateWidths(IReadOnlyList<RTGridColumn> columns,int total)
    {
        long sum=columns.Sum(x=>(long)Math.Max(20,x.Width));var result=new int[columns.Count];int used=0;
        for(int i=0;i<columns.Count;i++){result[i]=i==columns.Count-1?total-used:Math.Max(24,(int)(total*Math.Max(20,columns[i].Width)/sum));used+=result[i];}
        return result;
    }
    private static StringFormat Format(bool rtl,StringAlignment alignment)
    {
        var f=new StringFormat{Alignment=alignment,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
        if(rtl)f.FormatFlags|=StringFormatFlags.DirectionRightToLeft;return f;
    }
    private static bool IsNumeric(object? value)=>value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal;
    private static string Display(object? value)=>value switch
    {
        null=>"",
        DateTime d=>RTCalendar.Format(d),
        DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),
        IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??"",
        _=>Convert.ToString(value,CultureInfo.CurrentCulture)??""
    };
    private static void WriteDocument(Stream output,IReadOnlyList<byte[]> images,int pageWidth,int pageHeight,int rasterWidth,int rasterHeight)
    {
        using var writer=new BinaryWriter(output,new UTF8Encoding(false),true);
        void A(string text)=>writer.Write(Encoding.ASCII.GetBytes(text));
        var offsets=new List<long>{0};
        A("%PDF-1.4\n%RTWF\n");
        void Obj(int id,Action body){offsets.Add(output.Position);A(id+" 0 obj\n");body();A("\nendobj\n");}
        Obj(1,()=>A("<< /Type /Catalog /Pages 2 0 R >>"));
        string kids=string.Join(" ",Enumerable.Range(0,images.Count).Select(i=>(3+i*3)+" 0 R"));
        Obj(2,()=>A("<< /Type /Pages /Count "+images.Count+" /Kids ["+kids+"] >>"));
        for(int i=0;i<images.Count;i++)
        {
            int pageId=3+i*3,imageId=pageId+1,contentId=pageId+2;var jpg=images[i];
            Obj(pageId,()=>A("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "+pageWidth+" "+pageHeight+"] /Resources << /XObject << /Im0 "+imageId+" 0 R >> >> /Contents "+contentId+" 0 R >>"));
            Obj(imageId,()=>{A("<< /Type /XObject /Subtype /Image /Width "+rasterWidth+" /Height "+rasterHeight+" /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "+jpg.Length+" >>\nstream\n");writer.Write(jpg);A("\nendstream");});
            string content="q "+pageWidth+" 0 0 "+pageHeight+" 0 0 cm /Im0 Do Q";
            Obj(contentId,()=>A("<< /Length "+Encoding.ASCII.GetByteCount(content)+" >>\nstream\n"+content+"\nendstream"));
        }
        long xref=output.Position;A("xref\n0 "+offsets.Count+"\n0000000000 65535 f \n");
        for(int i=1;i<offsets.Count;i++)A(offsets[i].ToString("0000000000",CultureInfo.InvariantCulture)+" 00000 n \n");
        A("trailer\n<< /Size "+offsets.Count+" /Root 1 0 R >>\nstartxref\n"+xref.ToString(CultureInfo.InvariantCulture)+"\n%%EOF");
    }
}
