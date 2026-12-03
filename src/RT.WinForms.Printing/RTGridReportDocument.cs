using System.ComponentModel;
using System.Drawing.Printing;
using RT.WinForms.Core;
using RT.WinForms.Grid;

namespace RT.WinForms.Printing;

public sealed record RTReportOptions(
    string Title,
    string? Subtitle=null,
    string? HeaderText=null,
    string? FooterText=null,
    bool Landscape=false,
    bool ShowPageNumbers=true,
    bool ShowGeneratedAt=true,
    int Margin=45,
    Font? TitleFont=null,
    Font? BodyFont=null,
    Image? Logo=null);

public sealed class RTGridReportDocument:PrintDocument
{
    private readonly IRTGridSource source;
    private readonly RTGridColumn[] columns;
    private readonly RTReportOptions options;
    private int row;
    private int page;
    private Font? ownedTitleFont;
    private Font? ownedBodyFont;

    public RTGridReportDocument(IRTGridSource source,IEnumerable<RTGridColumn> columns,RTReportOptions options)
    {
        this.source=source??throw new ArgumentNullException(nameof(source));
        this.columns=columns?.ToArray()??throw new ArgumentNullException(nameof(columns));
        if(this.columns.Length==0)throw new ArgumentException("At least one column is required.",nameof(columns));
        this.options=options??throw new ArgumentNullException(nameof(options));
        if(string.IsNullOrWhiteSpace(options.Title))throw new ArgumentException("Report title is required.",nameof(options));
        int margin=Math.Clamp(options.Margin,10,250);
        DefaultPageSettings.Margins=new Margins(margin,margin,margin,margin);
        DefaultPageSettings.Landscape=options.Landscape;
        DocumentName=options.Title;
    }

    protected override void OnBeginPrint(PrintEventArgs e)
    {
        row=0;page=0;
        ownedTitleFont=options.TitleFont is null?new Font("Segoe UI",16,FontStyle.Bold):(Font)options.TitleFont.Clone();
        ownedBodyFont=options.BodyFont is null?new Font("Segoe UI",9):(Font)options.BodyFont.Clone();
        base.OnBeginPrint(e);
    }

    protected override void OnEndPrint(PrintEventArgs e)
    {
        ownedTitleFont?.Dispose();ownedTitleFont=null;ownedBodyFont?.Dispose();ownedBodyFont=null;
        base.OnEndPrint(e);
    }

    protected override void OnPrintPage(PrintPageEventArgs e)
    {
        var g=e.Graphics??throw new InvalidOperationException("Print graphics unavailable.");
        var titleFont=ownedTitleFont??SystemFonts.DefaultFont;
        var bodyFont=ownedBodyFont??SystemFonts.DefaultFont;
        using var bold=new Font(bodyFont,FontStyle.Bold);
        var bounds=e.MarginBounds;page++;
        float y=bounds.Top;

        int logoWidth=options.Logo is null?0:Math.Min(64,bounds.Width/6);
        if(options.Logo is not null)
        {
            float ratio=Math.Min((float)logoWidth/options.Logo.Width,64f/options.Logo.Height);
            var logoRect=new RectangleF(bounds.Left,y,options.Logo.Width*ratio,options.Logo.Height*ratio);
            g.DrawImage(options.Logo,logoRect);logoWidth=(int)logoRect.Width+12;
        }

        var titleRect=new RectangleF(bounds.Left+logoWidth,y,bounds.Width-logoWidth,32);
        using var titleBrush=new SolidBrush(Color.Black);
        g.DrawString(options.Title,titleFont,titleBrush,titleRect);
        y+=34;

        if(!string.IsNullOrWhiteSpace(options.Subtitle))
        {
            using var muted=new SolidBrush(Color.DimGray);
            g.DrawString(options.Subtitle,bodyFont,muted,new RectangleF(bounds.Left+logoWidth,y,bounds.Width-logoWidth,22));
            y+=22;
        }

        if(!string.IsNullOrWhiteSpace(options.HeaderText))
        {
            using var muted=new SolidBrush(Color.DimGray);
            g.DrawString(options.HeaderText,bodyFont,muted,new RectangleF(bounds.Left,y,bounds.Width,20));
            y+=22;
        }

        using var divider=new Pen(Color.Gainsboro);
        g.DrawLine(divider,bounds.Left,y,bounds.Right,y);y+=8;

        float footerHeight=options.ShowPageNumbers||options.ShowGeneratedAt||!string.IsNullOrWhiteSpace(options.FooterText)?28:0;
        float usableBottom=bounds.Bottom-footerHeight;
        float rowHeight=Math.Max(22,bodyFont.GetHeight(g)+9);
        float[] widths=ComputeWidths(g,bodyFont,bounds.Width);
        DrawHeader(g,bold,bounds.Left,y,rowHeight,widths);y+=rowHeight;

        while(row<source.RowCount&&y+rowHeight<=usableBottom)
        {
            DrawRow(g,bodyFont,bounds.Left,y,rowHeight,widths,row);
            row++;y+=rowHeight;
        }

        if(footerHeight>0)DrawFooter(g,bodyFont,bounds.Left,bounds.Bottom-footerHeight,bounds.Width,footerHeight);
        e.HasMorePages=row<source.RowCount;
        base.OnPrintPage(e);
    }

    private float[] ComputeWidths(Graphics g,Font font,int total)
    {
        var desired=columns.Select(c=>Math.Max(55,Math.Min(260,Math.Max(c.Width,TextRenderer.MeasureText(c.Caption,font).Width+18)))).Select(x=>(float)x).ToArray();
        float sum=desired.Sum();if(sum<=0)return Enumerable.Repeat((float)total/columns.Length,columns.Length).ToArray();
        float scale=total/sum;for(int i=0;i<desired.Length;i++)desired[i]=Math.Max(35,desired[i]*scale);
        float actual=desired.Sum();if(actual!=total)desired[^1]+=total-actual;return desired;
    }

    private void DrawHeader(Graphics g,Font font,float x,float y,float h,float[] widths)
    {
        using var fill=new SolidBrush(Color.FromArgb(240,240,246));using var pen=new Pen(Color.Silver);using var text=new SolidBrush(Color.Black);
        for(int i=0;i<columns.Length;i++)
        {
            var r=new RectangleF(x,y,widths[i],h);g.FillRectangle(fill,r);g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);
            var tr=RectangleF.Inflate(r,-5,-2);g.DrawString(columns[i].Caption,font,text,tr);x+=widths[i];
        }
    }

    private void DrawRow(Graphics g,Font font,float x,float y,float h,float[] widths,int rowIndex)
    {
        using var pen=new Pen(Color.Gainsboro);using var text=new SolidBrush(Color.Black);
        for(int i=0;i<columns.Length;i++)
        {
            var r=new RectangleF(x,y,widths[i],h);g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);
            var value=source.GetValue(rowIndex,columns[i].Key);string display=value switch
            {
                DateTime d=>RTCalendar.Format(d),
                DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),
                _=>Convert.ToString(value,System.Globalization.CultureInfo.CurrentCulture)??string.Empty
            };
            var tr=RectangleF.Inflate(r,-5,-2);g.DrawString(display,font,text,tr);x+=widths[i];
        }
    }

    private void DrawFooter(Graphics g,Font font,float x,float y,float width,float height)
    {
        using var pen=new Pen(Color.Gainsboro);using var brush=new SolidBrush(Color.DimGray);g.DrawLine(pen,x,y,x+width,y);y+=6;
        string left=options.FooterText??string.Empty;
        if(options.ShowGeneratedAt)
        {
            string stamp=DateTime.Now.ToString("yyyy-MM-dd HH:mm",System.Globalization.CultureInfo.InvariantCulture);
            left=string.IsNullOrWhiteSpace(left)?"Generated "+stamp:left+" · "+stamp;
        }
        if(!string.IsNullOrWhiteSpace(left))g.DrawString(left,font,brush,new RectangleF(x,y,width*.75f,height-6));
        if(options.ShowPageNumbers)
        {
            using var sf=new StringFormat{Alignment=StringAlignment.Far};
            g.DrawString("Page "+page.ToString(System.Globalization.CultureInfo.InvariantCulture),font,brush,new RectangleF(x+width*.75f,y,width*.25f,height-6),sf);
        }
    }

    public void ShowPreview(IWin32Window? owner=null)
    {
        using var preview=new PrintPreviewDialog{Document=this,Width=1100,Height=760};preview.ShowDialog(owner);
    }
}