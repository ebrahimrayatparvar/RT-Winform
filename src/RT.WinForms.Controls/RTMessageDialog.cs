using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public sealed record RTMessageDialogOptions(
    string Text,
    string Caption,
    MessageBoxButtons Buttons=MessageBoxButtons.OK,
    MessageBoxIcon Icon=MessageBoxIcon.None,
    string? Details=null,
    string? CheckBoxText=null,
    bool CheckBoxValue=false);

public sealed record RTMessageDialogResult(DialogResult Result,bool CheckBoxValue);

public static class RTMessageDialog
{
    public static DialogResult Show(IWin32Window? owner,string text,string caption,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None)
        =>Show(owner,new RTMessageDialogOptions(text,caption,buttons,icon)).Result;

    public static RTMessageDialogResult Show(IWin32Window? owner,RTMessageDialogOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        using var form=new Form{
            Text=options.Caption,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,
            MinimizeBox=false,MaximizeBox=false,ShowInTaskbar=false,KeyPreview=true,AutoScaleMode=AutoScaleMode.Dpi,
            ClientSize=new Size(520,string.IsNullOrEmpty(options.Details)?220:260)
        };
        RTSettings.ApplyTo(form);var theme=RTThemeManager.Current;

        var iconBox=new PictureBox{Location=new Point(20,22),Size=new Size(48,48),SizeMode=PictureBoxSizeMode.CenterImage,Image=Icon(options.Icon)?.ToBitmap()};
        var text=new TextBox{
            Location=new Point(82,20),Width=414,Height=92,Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,
            BackColor=theme.Surface,ForeColor=theme.Text,Text=options.Text,ScrollBars=ScrollBars.Vertical,TabStop=false
        };
        var check=new RTCheckBox{Location=new Point(82,118),Width=390,Height=28,Visible=!string.IsNullOrWhiteSpace(options.CheckBoxText),Text=options.CheckBoxText??string.Empty,Checked=options.CheckBoxValue};
        var detailsButton=new RTButton{Location=new Point(20,150),Size=new Size(100,34),Text="Details",VisualStyle=RTButtonStyle.Flat,Visible=!string.IsNullOrEmpty(options.Details)};
        var details=new RTMemoEdit{Location=new Point(20,192),Size=new Size(476,120),ReadOnly=true,Text=options.Details??string.Empty,Visible=false,ScrollBars=ScrollBars.Vertical};

        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=54,FlowDirection=RTSettings.Current.RightToLeft?FlowDirection.LeftToRight:FlowDirection.RightToLeft,Padding=new Padding(8)};
        foreach(var spec in ButtonSpecs(options.Buttons))
        {
            var b=new RTButton{Text=spec.Text,DialogResult=spec.Result,Width=92,Height=36,VisualStyle=spec.Primary?RTButtonStyle.Primary:RTButtonStyle.Outline};
            buttons.Controls.Add(b);
            if(spec.Primary)form.AcceptButton=b;
            if(spec.Result==DialogResult.Cancel)form.CancelButton=b;
        }

        detailsButton.Click+=(_,_)=>{
            details.Visible=!details.Visible;detailsButton.Text=details.Visible?"Hide details":"Details";
            form.ClientSize=new Size(form.ClientSize.Width,details.Visible?390:220);
        };
        form.KeyDown+=(_,e)=>{
            if(e.Control&&e.KeyCode==Keys.C)
            {
                Clipboard.SetText(options.Text+(string.IsNullOrEmpty(options.Details)?string.Empty:Environment.NewLine+Environment.NewLine+options.Details));
                e.SuppressKeyPress=true;
            }
        };
        form.Controls.Add(iconBox);form.Controls.Add(text);form.Controls.Add(check);form.Controls.Add(detailsButton);form.Controls.Add(details);form.Controls.Add(buttons);
        var result=form.ShowDialog(owner);iconBox.Image?.Dispose();
        return new RTMessageDialogResult(result,check.Checked);
    }

    private static Icon? Icon(MessageBoxIcon icon)=>icon switch
    {
        MessageBoxIcon.Error=>SystemIcons.Error,
        MessageBoxIcon.Warning=>SystemIcons.Warning,
        MessageBoxIcon.Information=>SystemIcons.Information,
        MessageBoxIcon.Question=>SystemIcons.Question,
        _=>null
    };

    private static (string Text,DialogResult Result,bool Primary)[] ButtonSpecs(MessageBoxButtons buttons)=>buttons switch
    {
        MessageBoxButtons.OK=>[("OK",DialogResult.OK,true)],
        MessageBoxButtons.OKCancel=>[("Cancel",DialogResult.Cancel,false),("OK",DialogResult.OK,true)],
        MessageBoxButtons.YesNo=>[("No",DialogResult.No,false),("Yes",DialogResult.Yes,true)],
        MessageBoxButtons.YesNoCancel=>[("Cancel",DialogResult.Cancel,false),("No",DialogResult.No,false),("Yes",DialogResult.Yes,true)],
        MessageBoxButtons.RetryCancel=>[("Cancel",DialogResult.Cancel,false),("Retry",DialogResult.Retry,true)],
        MessageBoxButtons.AbortRetryIgnore=>[("Ignore",DialogResult.Ignore,false),("Retry",DialogResult.Retry,true),("Abort",DialogResult.Abort,false)],
        MessageBoxButtons.CancelTryContinue=>[("Continue",DialogResult.Continue,true),("Try Again",DialogResult.TryAgain,false),("Cancel",DialogResult.Cancel,false)],
        _=>[("OK",DialogResult.OK,true)]
    };
}
