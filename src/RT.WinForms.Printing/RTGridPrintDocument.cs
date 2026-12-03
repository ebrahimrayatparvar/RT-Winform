using System.Drawing.Printing;
using RT.WinForms.Core;
using RT.WinForms.Grid;
namespace RT.WinForms.Printing;
public sealed class RTGridPrintDocument:PrintDocument
{
    private readonly IRTGridSource source;private readonly RTGridColumn[] columns;private int row;
    public RTGridPrintDocument(IRTGridSource source,IEnumerable<RTGridColumn> columns){this.source=source??throw new ArgumentNullException(nameof(source));this.columns=columns.ToArray();if(this.columns.Length==0)throw new ArgumentException("Select at least one column.",nameof(columns));}
    protected override void OnBeginPrint(PrintEventArgs e){row=0;base.OnBeginPrint(e);}
    protected override void OnPrintPage(PrintPageEventArgs e)
    {
        var g=e.Graphics??throw new InvalidOperationException("Graphics unavailable.");var bounds=e.MarginBounds;using var font=new Font("Segoe UI",9);using var bold=new Font(font,FontStyle.Bold);using var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap,LineAlignment=StringAlignment.Center};
        float h=Math.Max(20,font.GetHeight(g)+8);float w=(float)bounds.Width/columns.Length;
        if(bounds.Height<h*2||w<5)throw new InvalidOperationException("Page margins do not leave enough space for the table.");
        void DrawRow(float y,bool header){for(int i=0;i<columns.Length;i++){var c=columns[i];object? v=header?c.Caption:source.GetValue(row,c.Key);string text=v switch{DateTime d=>RTCalendar.Format(d),DateOnly d=>RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),_=>Convert.ToString(v)??""};var r=new RectangleF(bounds.Left+i*w,y,w,h);if(header)g.FillRectangle(Brushes.Gainsboro,r);g.DrawRectangle(Pens.Gray,r.X,r.Y,r.Width,r.Height);r.Inflate(-3,0);g.DrawString(text,header?bold:font,Brushes.Black,r,format);}}
        DrawRow(bounds.Top,true);float y=bounds.Top+h;while(row<source.RowCount&&y+h<=bounds.Bottom){DrawRow(y,false);row++;y+=h;}e.HasMorePages=row<source.RowCount;base.OnPrintPage(e);
    }
    public void ShowPreview(IWin32Window? owner=null){using var preview=new PrintPreviewDialog{Document=this,Width=1000,Height=720};preview.ShowDialog(owner);}
    public bool PrintToPdf(string path)
    {
        var printer=PrinterSettings.InstalledPrinters.Cast<string>().FirstOrDefault(n=>string.Equals(n,"Microsoft Print to PDF",StringComparison.OrdinalIgnoreCase));
        if(printer is null)return false;
        var previous=PrinterSettings;var controller=PrintController;
        try{PrinterSettings=new PrinterSettings{PrinterName=printer,PrintToFile=true,PrintFileName=Path.GetFullPath(path)};PrintController=new StandardPrintController();Print();return File.Exists(path);}
        finally{PrinterSettings=previous;PrintController=controller;}
    }
}