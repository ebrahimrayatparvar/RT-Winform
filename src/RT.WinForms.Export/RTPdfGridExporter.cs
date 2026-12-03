using System.Drawing.Imaging;
using System.Globalization;
using System.Text;
using RT.WinForms.Core;
using RT.WinForms.Grid;

namespace RT.WinForms.Export;

public sealed record RTRasterPdfExportOptions(
    string? Title=null,
    bool Landscape=false,
    int Dpi=120,
    int Margin=36,
    int RowHeight=28,
    int HeaderHeight=34,
    bool RightToLeft=false,
    string FontName="Segoe UI",
    float FontSize=9f,
    long JpegQuality=88);

/// <summary>
/// Standalone rasterized PDF exporter. It does not depend on a PDF printer driver.
/// Text is rendered by GDI+ before being embedded, so Persian/Arabic shaping follows the selected Windows font.
/// </summary>
public static class RTPdfGridExporter
{
    private sealed record Page(byte[] Jpeg,int PixelWidth,int PixelHeight);

    public static void WritePdf(Stream output,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTRasterPdfExportOptions? options=null)
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(columns);
        if(!output.CanWrite)throw new ArgumentException("Output stream must be writable.",nameof(output));
        if(columns.Count==0)throw new ArgumentException("At least one column is required.",nameof(columns));
        options??=new();
        if(options.Dpi is <72 or >300||options.Margin<0||options.RowHeight<16||options.HeaderHeight<18||options.FontSize<=0)throw new ArgumentOutOfRangeException(nameof(options));

        var pages=RenderPages(source,columns,options);
        WriteDocument(output,pages,options);
    }

    public static void WritePdf(string path,IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTRasterPdfExportOptions? options=null)
    {
        using var stream=File.Create(path);WritePdf(stream,source,columns,options);
    }

    private static List<Page> RenderPages(IRTGridSource source,IReadOnlyList<RTGridColumn> columns,RTRasterPdfExportOptions o)
    {
        float pageWidthPt=o.Landscape?842:595,pageHeightPt=o.Landscape?595:842;
        int width=(int)Math.Ceiling(pageWidthPt/72*o.Dpi),height=(int)Math.Ceiling(pageHeightPt/72*o.Dpi);
        int margin=(int)Math.Round(o.Margin/72f*o.Dpi),rowHeight=(int)Math.Round(o.RowHeight/72f*o.Dpi),headerHeight=(int)Math.Round(o.HeaderHeight/72f*o.Dpi);
        int titleHeight=string.IsNullOrWhiteSpace(o.Title)?0:(int)Math.Round(42/72f*o.Dpi);
        int usableHeight=height-margin*2-titleHeight-headerHeight;
        int rowsPerPage=Math.Max(1,usableHeight/Math.Max(1,rowHeight));
        var result=new List<Page>();
        using var font=new Font(o.FontName,o.FontSize*o.Dpi/96f,FontStyle.Regular,GraphicsUnit.Point);
        using var headerFont=new Font(o.FontName,(o.FontSize+.5f)*o.Dpi/96f,FontStyle.Bold,GraphicsUnit.Point);
        using var titleFont=new Font(o.FontName,(o.FontSize+5f)*o.Dpi/96f,FontStyle.Bold,GraphicsUnit.Point);
        var widths=ColumnWidths(columns,width-margin*2);

        for(int start=0;start<Math.Max(1,source.RowCount);start+=rowsPerPage)
        {
            using var bitmap=new Bitmap(width,height,PixelFormat.Format24bppRgb);bitmap.SetResolution(o.Dpi,o.Dpi);
            using(var g=Graphics.FromImage(bitmap))
            {
                g.Clear(Color.White);g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                int y=margin;
                if(titleHeight>0){DrawText(g,o.Title!,titleFont,Brushes.Black,new Rectangle(margin,y,width-margin*2,titleHeight),o.RightToLeft,true);y+=titleHeight;}
                int x=margin;
                using var headerBrush=new SolidBrush(Color.FromArgb(238,236,250));
                using var borderPen=new Pen(Color.FromArgb(205,209,221));
                for(int c=0;c<columns.Count;c++)
                {
                    var r=new Rectangle(x,y,widths[c],headerHeight);g.FillRectangle(headerBrush,r);g.DrawRectangle(borderPen,r);
                    DrawText(g,columns[c].Caption,headerFont,Brushes.Black,Rectangle.Inflate(r,-6,-2),o.RightToLeft,false);x+=widths[c];
                }
                y+=headerHeight;
                int end=Math.Min(source.RowCount,start+rowsPerPage);
                if(source.RowCount==0)end=0;
                for(int row=start;row<end;row++)
                {
                    x=margin;
                    for(int c=0;c<columns.Count;c++)
                    {
                        var r=new Rectangle(x,y,widths[c],rowHeight);g.DrawRectangle(borderPen,r);
                        string text=FormatValue(source.GetValue(row,columns[c].Key));
                        DrawText(g,text,font,Brushes.Black,Rectangle.Inflate(r,-6,-2),o.RightToLeft,false);x+=widths[c];
                    }
                    y+=rowHeight;
                }
            }
            using var ms=new MemoryStream();
            var codec=ImageCodecInfo.GetImageEncoders().First(x=>x.FormatID==ImageFormat.Jpeg.Guid);
            using var parameters=new EncoderParameters(1);parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,Math.Clamp(o.JpegQuality,30,100));
            bitmap.Save(ms,codec,parameters);result.Add(new Page(ms.ToArray(),width,height));
            if(source.RowCount==0)break;
        }
        return result;
    }

    private static int[] ColumnWidths(IReadOnlyList<RTGridColumn> columns,int total)
    {
        long weights=columns.Sum(c=>(long)Math.Max(20,c.Width));int used=0;var result=new int[columns.Count];
        for(int i=0;i<columns.Count;i++){result[i]=i==columns.Count-1?total-used:(int)Math.Max(20L,(long)total*Math.Max(20,columns[i].Width)/Math.Max(1,weights));used+=result[i];}
        return result;
    }

    private static string FormatValue(object? value)=>value switch
    {
        null=>"",
        DateTime d=>RTCalendar.Format(d),
        DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),
        IFormattable f=>f.ToString(null,CultureInfo.CurrentCulture)??"",
        _=>value.ToString()??""
    };

    private static void DrawText(Graphics g,string text,Font font,Brush brush,Rectangle rect,bool rtl,bool center)
    {
        using var format=new StringFormat(StringFormat.GenericDefault){Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:rtl?StringAlignment.Far:StringAlignment.Near};
        if(rtl)format.FormatFlags|=StringFormatFlags.DirectionRightToLeft;
        g.DrawString(text,font,brush,rect,format);
    }

    private static void WriteDocument(Stream output,List<Page> pages,RTRasterPdfExportOptions o)
    {
        using var writer=new BinaryWriter(output,Encoding.ASCII,true);
        void A(string s)=>writer.Write(Encoding.ASCII.GetBytes(s));
        A("%PDF-1.4\n%RTWF\n");
        int count=2+pages.Count*3;var offsets=new long[count+1];
        void Obj(int id,Action body){offsets[id]=output.Position;A(id+" 0 obj\n");body();A("\nendobj\n");}
        Obj(1,()=>A("<< /Type /Catalog /Pages 2 0 R >>"));
        Obj(2,()=>A("<< /Type /Pages /Count "+pages.Count+" /Kids ["+string.Join(" ",Enumerable.Range(0,pages.Count).Select(i=>(3+i*3)+" 0 R"))+"] >>"));
        float pageW=o.Landscape?842:595,pageH=o.Landscape?595:842;
        for(int i=0;i<pages.Count;i++)
        {
            int pageId=3+i*3,imageId=pageId+1,contentId=pageId+2;var p=pages[i];
            Obj(pageId,()=>A($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {pageW.ToString(CultureInfo.InvariantCulture)} {pageH.ToString(CultureInfo.InvariantCulture)}] /Resources << /XObject << /Im0 {imageId} 0 R >> >> /Contents {contentId} 0 R >>"));
            Obj(imageId,()=>{A($"<< /Type /XObject /Subtype /Image /Width {p.PixelWidth} /Height {p.PixelHeight} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {p.Jpeg.Length} >>\nstream\n");writer.Write(p.Jpeg);A("\nendstream");});
            var content=Encoding.ASCII.GetBytes($"q {pageW.ToString(CultureInfo.InvariantCulture)} 0 0 {pageH.ToString(CultureInfo.InvariantCulture)} 0 0 cm /Im0 Do Q");
            Obj(contentId,()=>{A($"<< /Length {content.Length} >>\nstream\n");writer.Write(content);A("\nendstream");});
        }
        long xref=output.Position;A("xref\n0 "+(count+1)+"\n0000000000 65535 f \n");
        for(int i=1;i<=count;i++)A(offsets[i].ToString("0000000000",CultureInfo.InvariantCulture)+" 00000 n \n");
        A("trailer\n<< /Size "+(count+1)+" /Root 1 0 R >>\nstartxref\n"+xref+"\n%%EOF");
    }
}
