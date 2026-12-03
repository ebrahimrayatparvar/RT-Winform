namespace RT.WinForms.Spreadsheet;

public sealed class RTSpreadsheetHyperlinkEventArgs:EventArgs
{
    public RTCellAddress Address{get;}
    public string Hyperlink{get;}
    public bool Handled{get;set;}
    public RTSpreadsheetHyperlinkEventArgs(RTCellAddress address,string hyperlink){Address=address;Hyperlink=hyperlink;}
}
