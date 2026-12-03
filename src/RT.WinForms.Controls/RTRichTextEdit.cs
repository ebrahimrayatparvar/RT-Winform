using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

[DefaultEvent(nameof(TextChanged))]
public class RTRichTextEdit:UserControl
{
    private readonly RichTextBox editor=new(){Dock=DockStyle.Fill,BorderStyle=BorderStyle.None,DetectUrls=true};
    private readonly RTFlowLayoutPanel toolbar=new(){Dock=DockStyle.Top,Height=40,WrapContents=false,AutoScroll=true,Padding=new Padding(3)};
    private readonly RTButton bold=new(){Text="B",Width=38,VisualStyle=RTButtonStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold)};
    private readonly RTButton italic=new(){Text="I",Width=38,VisualStyle=RTButtonStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Italic)};
    private readonly RTButton underline=new(){Text="U",Width=38,VisualStyle=RTButtonStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Underline)};
    private readonly RTButton bullets=new(){Text="• List",Width=58,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton left=new(){Text="≡L",Width=42,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton center=new(){Text="≡C",Width=42,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton right=new(){Text="R≡",Width=42,VisualStyle=RTButtonStyle.Flat};

    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override string Text{get=>editor?.Text??base.Text;set{if(editor is null)base.Text=value;else editor.Text=value??string.Empty;}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Rtf{get=>editor.Rtf;set=>editor.Rtf=value??string.Empty;}
    [DefaultValue(false)]public bool ReadOnly{get=>editor.ReadOnly;set{editor.ReadOnly=value;toolbar.Enabled=!value;}}
    [DefaultValue(true)]public bool ShowToolbar{get=>toolbar.Visible;set=>toolbar.Visible=value;}
    [DefaultValue(true)]public bool DetectUrls{get=>editor.DetectUrls;set=>editor.DetectUrls=value;}
    public event LinkClickedEventHandler? LinkClicked;

    public RTRichTextEdit()
    {
        Size=new Size(420,220);Controls.Add(editor);Controls.Add(toolbar);toolbar.Controls.AddRange(new Control[]{bold,italic,underline,bullets,left,center,right});
        bold.Click+=(_,_)=>ToggleStyle(FontStyle.Bold);italic.Click+=(_,_)=>ToggleStyle(FontStyle.Italic);underline.Click+=(_,_)=>ToggleStyle(FontStyle.Underline);
        bullets.Click+=(_,_)=>editor.SelectionBullet=!editor.SelectionBullet;
        left.Click+=(_,_)=>editor.SelectionAlignment=HorizontalAlignment.Left;center.Click+=(_,_)=>editor.SelectionAlignment=HorizontalAlignment.Center;right.Click+=(_,_)=>editor.SelectionAlignment=HorizontalAlignment.Right;
        editor.TextChanged+=(_,e)=>OnTextChanged(e);editor.LinkClicked+=(s,e)=>LinkClicked?.Invoke(this,e);
        RTThemeManager.Changed+=ThemeChanged;RTSettings.Changed+=SettingsChanged;ApplyTheme();ApplySettings();
    }

    private void ToggleStyle(FontStyle style)
    {
        var current=editor.SelectionFont??editor.Font;FontStyle next=current.Style.HasFlag(style)?current.Style&~style:current.Style|style;
        try{editor.SelectionFont=new Font(current,next);}catch(ArgumentException){}
        editor.Focus();
    }
    public void LoadRtf(string path)=>editor.LoadFile(path,RichTextBoxStreamType.RichText);
    public void SaveRtf(string path)=>editor.SaveFile(path,RichTextBoxStreamType.RichText);
    public void LoadPlainText(string path)=>editor.LoadFile(path,RichTextBoxStreamType.PlainText);
    public void SavePlainText(string path)=>editor.SaveFile(path,RichTextBoxStreamType.PlainText);

    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=toolbar.BackColor=editor.BackColor=t.Surface;ForeColor=editor.ForeColor=t.Text;Invalidate(true);}
    private void ApplySettings(){RightToLeft=editor.RightToLeft=RTSettings.Current.RightToLeft?RightToLeft.Yes:RightToLeft.No;}
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void SettingsChanged(object? s,EventArgs e)=>ApplySettings();
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;RTSettings.Changed-=SettingsChanged;}base.Dispose(disposing);}
}