using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public static class RTSpreadsheetProtectionDialog
{
    public static bool Protect(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.ProtectSheet","Protect sheet"),StartPosition=FormStartPosition.CenterParent,Width=480,Height=300,MinimizeBox=false,MaximizeBox=false};
        var password=new RTPasswordEdit{Width=280};
        var allowFormat=new RTCheckBox{Text=RTLocalization.Text("Spreadsheet.AllowFormat","Allow formatting"),AutoSize=true};
        var allowStructure=new RTCheckBox{Text=RTLocalization.Text("Spreadsheet.AllowStructure","Allow row/column changes"),AutoSize=true};
        var note=new RTLabel{Text=RTLocalization.Text("Spreadsheet.ProtectionNote","Protection prevents UI edits; it does not encrypt the workbook file."),AutoSize=false,Height=48,Tone=RTLabelTone.Muted};
        var layout=new RTLayoutControl{Dock=DockStyle.Fill};
        layout.AddField(RTLocalization.Text("Spreadsheet.Password","Password"),password);layout.AddField("",allowFormat);layout.AddField("",allowStructure);layout.AddField("",note);
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(layout);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        if(form.ShowDialog(owner)!=DialogResult.OK)return false;sheet.Protect(password.Text,allowFormat.Checked,allowStructure.Checked);return true;
    }

    public static bool Unprotect(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);if(!sheet.IsProtected)return true;
        if(!sheet.Protection.HasPassword)return sheet.Unprotect();
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.UnprotectSheet","Unprotect sheet"),StartPosition=FormStartPosition.CenterParent,Width=440,Height=190,MinimizeBox=false,MaximizeBox=false};
        var password=new RTPasswordEdit{Dock=DockStyle.Top,Margin=new Padding(12)};
        var label=new RTLabel{Text=RTLocalization.Text("Spreadsheet.Password","Password"),Dock=DockStyle.Top,Height=28};
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(password);form.Controls.Add(label);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        while(form.ShowDialog(owner)==DialogResult.OK)
        {
            if(sheet.Unprotect(password.Text))return true;
            RTMessageBox.Show(form,RTLocalization.Text("Spreadsheet.InvalidPassword","The password is incorrect."),form.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);password.SelectAll();
        }
        return false;
    }
}
