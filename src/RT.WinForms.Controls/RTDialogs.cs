using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public static class RTColorDialog
{
    public static bool TrySelect(IWin32Window? owner,Color initial,out Color color)
    {
        using var form=new Form{Text="Select color",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(420,330),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,RightToLeft=RTSettings.Current.RightToLeft?RightToLeft.Yes:RightToLeft.No,RightToLeftLayout=RTSettings.Current.RightToLeft};
        var picker=new RTColorPicker{Dock=DockStyle.Fill,Value=initial};var buttons=Buttons();
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(picker);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        bool accepted=form.ShowDialog(owner)==DialogResult.OK;color=accepted?picker.Value:initial;return accepted;
    }
    private static FlowLayoutPanel Buttons()=>new(){Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(8,4,8,4),WrapContents=false};
}
public static class RTFontDialog
{
    public static Font? Select(IWin32Window? owner,Font initial)
    {
        using var form=new Form{Text="Select font",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(500,420),FormBorderStyle=FormBorderStyle.SizableToolWindow,RightToLeft=RTSettings.Current.RightToLeft?RightToLeft.Yes:RightToLeft.No,RightToLeftLayout=RTSettings.Current.RightToLeft};
        var picker=new RTFontPicker{Dock=DockStyle.Fill,Value=initial};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(8,4,8,4),WrapContents=false};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(picker);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        return form.ShowDialog(owner)==DialogResult.OK?picker.Value:null;
    }
}
public static class RTMessageBox
{
    public static DialogResult Show(IWin32Window? owner,string text,string caption,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None)
    {
        using var form=new Form{Text=caption,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,ClientSize=new Size(500,210),FormBorderStyle=FormBorderStyle.FixedDialog,KeyPreview=true,RightToLeft=RTSettings.Current.RightToLeft?RightToLeft.Yes:RightToLeft.No,RightToLeftLayout=RTSettings.Current.RightToLeft};
        var body=new RTCardPanel{Dock=DockStyle.Fill,Padding=new Padding(18),CornerRadius=0,ShadowDepth=0};
        var actions=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(8,6,8,6),WrapContents=false};
        var content=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=icon==MessageBoxIcon.None?1:2,RowCount=1,Padding=Padding.Empty};
        if(icon!=MessageBoxIcon.None){content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,64));content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));content.Controls.Add(CreateIcon(icon),0,0);}else content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        var label=new RTLabel{Text=text,Dock=DockStyle.Fill,AutoEllipsis=true,TextAlign=RTSettings.Current.RightToLeft?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft,Padding=new Padding(8)};
        content.Controls.Add(label,icon==MessageBoxIcon.None?0:1,0);
        RTButton Add(string key,string fallback,DialogResult result,bool primary=false){var b=new RTButton{Text=RTLocalization.Text(key,fallback),DialogResult=result,VisualStyle=primary?RTButtonStyle.Primary:RTButtonStyle.Outline,Width=110};actions.Controls.Add(b);if(primary)form.AcceptButton=b;if(result==DialogResult.Cancel)form.CancelButton=b;return b;}
        switch(buttons){case MessageBoxButtons.OK:Add("Common.OK","OK",DialogResult.OK,true);break;case MessageBoxButtons.OKCancel:Add("Common.OK","OK",DialogResult.OK,true);Add("Common.Cancel","Cancel",DialogResult.Cancel);break;case MessageBoxButtons.YesNo:Add("Message.Yes","Yes",DialogResult.Yes,true);Add("Message.No","No",DialogResult.No);break;case MessageBoxButtons.YesNoCancel:Add("Message.Yes","Yes",DialogResult.Yes,true);Add("Message.No","No",DialogResult.No);Add("Common.Cancel","Cancel",DialogResult.Cancel);break;case MessageBoxButtons.RetryCancel:Add("Message.Retry","Retry",DialogResult.Retry,true);Add("Common.Cancel","Cancel",DialogResult.Cancel);break;case MessageBoxButtons.AbortRetryIgnore:Add("Message.Retry","Retry",DialogResult.Retry,true);Add("Message.Ignore","Ignore",DialogResult.Ignore);Add("Message.Abort","Abort",DialogResult.Abort);break;}
        body.Controls.Add(content);body.Controls.Add(actions);form.Controls.Add(body);
        form.KeyDown+=(_,e)=>{if(e.Control&&e.KeyCode==Keys.C){Clipboard.SetText(caption+Environment.NewLine+text);e.SuppressKeyPress=true;}};
        return form.ShowDialog(owner);
    }
    private static Control CreateIcon(MessageBoxIcon icon)
    {
        var p=RTThemeManager.Profile.Palette;string glyph;Color color;int value=(int)icon;
        if(value==(int)MessageBoxIcon.Error){glyph="×";color=p.Danger;}else if(value==(int)MessageBoxIcon.Warning){glyph="!";color=p.Warning;}else if(value==(int)MessageBoxIcon.Question){glyph="?";color=p.Info;}else{glyph="i";color=p.Info;}
        return new RTBadge{Text=glyph,BadgeColor=color,Size=new Size(44,44),Anchor=AnchorStyles.None,Font=new Font("Segoe UI",18,FontStyle.Bold)};
    }
}
