namespace RT.WinForms.Controls;
public static class RTOpenFileDialog
{
    public static string[] Select(IWin32Window? owner,string filter="All files|*.*",bool multiple=false){using var d=new OpenFileDialog{Filter=filter,Multiselect=multiple,CheckFileExists=true};return d.ShowDialog(owner)==DialogResult.OK?d.FileNames:Array.Empty<string>();}
}
public static class RTSaveFileDialog
{
    public static string? Select(IWin32Window? owner,string filter="All files|*.*",string fileName=""){using var d=new SaveFileDialog{Filter=filter,FileName=fileName,OverwritePrompt=true,AddExtension=true};return d.ShowDialog(owner)==DialogResult.OK?d.FileName:null;}
}
public static class RTInputDialog
{
    public static string? Show(IWin32Window? owner,string title,string prompt,string initial="")
    {
        using var form=new Form{Text=title,ClientSize=new Size(420,135),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        var label=new RTLabel{Text=prompt,Dock=DockStyle.Top};var input=new RTRoundedTextEdit{Text=initial,Dock=DockStyle.Top};
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text="OK",DialogResult=DialogResult.OK};var cancel=new RTButton{Text="Cancel",DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};buttons.Controls.Add(ok);buttons.Controls.Add(cancel);
        form.Controls.Add(input);form.Controls.Add(label);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;return form.ShowDialog(owner)==DialogResult.OK?input.Text:null;
    }
}