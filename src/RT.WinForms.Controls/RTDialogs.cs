using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public static class RTColorDialog
{
    public static bool TrySelect(IWin32Window? owner,Color initial,out Color color)
    {
        using var form=new Form{Text="Select color",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(420,330),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};
        var picker=new RTColorPicker{Dock=DockStyle.Fill,Value=initial};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(picker);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        bool accepted=form.ShowDialog(owner)==DialogResult.OK;color=accepted?picker.Value:initial;return accepted;
    }
}
public static class RTFontDialog
{
    public static Font? Select(IWin32Window? owner,Font initial)
    {
        using var form=new Form{Text="Select font",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(500,420),FormBorderStyle=FormBorderStyle.SizableToolWindow};
        var picker=new RTFontPicker{Dock=DockStyle.Fill,Value=initial};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(picker);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        if(form.ShowDialog(owner)!=DialogResult.OK)return null;return picker.Value;
    }
}
public static class RTMessageBox
{
    public static DialogResult Show(IWin32Window? owner,string text,string caption,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None)
    {
        using var form=new Form{Text=caption,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,ClientSize=new Size(460,180),FormBorderStyle=FormBorderStyle.FixedDialog};
        var panel=new RTCardPanel{Dock=DockStyle.Fill,Padding=new Padding(20)};var label=new RTLabel{Text=text,Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
        var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};
        void Add(string captionText,DialogResult result,bool primary=false){var b=new RTButton{Text=captionText,DialogResult=result,VisualStyle=primary?RTButtonStyle.Primary:RTButtonStyle.Outline};actions.Controls.Add(b);if(primary)form.AcceptButton=b;if(result==DialogResult.Cancel)form.CancelButton=b;}
        switch(buttons){case MessageBoxButtons.OK:Add("OK",DialogResult.OK,true);break;case MessageBoxButtons.OKCancel:Add("OK",DialogResult.OK,true);Add("Cancel",DialogResult.Cancel);break;case MessageBoxButtons.YesNo:Add("Yes",DialogResult.Yes,true);Add("No",DialogResult.No);break;case MessageBoxButtons.YesNoCancel:Add("Yes",DialogResult.Yes,true);Add("No",DialogResult.No);Add("Cancel",DialogResult.Cancel);break;case MessageBoxButtons.RetryCancel:Add("Retry",DialogResult.Retry,true);Add("Cancel",DialogResult.Cancel);break;case MessageBoxButtons.AbortRetryIgnore:Add("Retry",DialogResult.Retry,true);Add("Ignore",DialogResult.Ignore);Add("Abort",DialogResult.Abort);break;}
        panel.Controls.Add(label);panel.Controls.Add(actions);form.Controls.Add(panel);return form.ShowDialog(owner);
    }
}
