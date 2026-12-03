using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public static class RTSpreadsheetCellInfoDialog
{
    public static bool Show(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);if(sheet.CurrentAddress is not RTCellAddress address)return false;
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.CellInfo","Cell info")+" · "+address,StartPosition=FormStartPosition.CenterParent,Width=580,Height=430,MinimizeBox=false,MaximizeBox=false};
        var note=new RTMemoEdit{Width=390,Height=160,Text=sheet.Model.GetNote(address)??"",ScrollBars=ScrollBars.Vertical};
        var link=new RTRoundedTextEdit{Width=390,Text=sheet.Model.GetHyperlink(address)??"",PlaceholderText="https://..."};
        var layout=new RTLayoutControl{Dock=DockStyle.Fill};layout.AddField(RTLocalization.Text("Spreadsheet.Note","Note"),note);layout.AddField(RTLocalization.Text("Spreadsheet.Hyperlink","Hyperlink"),link);
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};
        var clear=new RTButton{Text=RTLocalization.Text("Common.Reset","Reset"),VisualStyle=RTButtonStyle.Outline};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        clear.Click+=(_,_)=>{note.Text="";link.Text="";};buttons.Controls.Add(ok);buttons.Controls.Add(clear);buttons.Controls.Add(cancel);
        form.Controls.Add(layout);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        if(form.ShowDialog(owner)!=DialogResult.OK)return false;sheet.SetCellNote(address.Row,address.Column,note.Text);sheet.SetCellHyperlink(address.Row,address.Column,link.Text);return true;
    }
}
