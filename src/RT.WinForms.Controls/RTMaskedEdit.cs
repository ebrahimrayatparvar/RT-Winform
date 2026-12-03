using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(TextChanged))]
public class RTMaskedEdit:UserControl
{
    private readonly MaskedTextBox editor=new(){BorderStyle=BorderStyle.None};
    private int radius=8;private bool invalid;
    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]public override string Text{get=>editor?.Text??base.Text;set{if(editor is null)base.Text=value;else editor.Text=value;}}
    [DefaultValue("")]public string Mask{get=>editor.Mask;set=>editor.Mask=value;}
    [DefaultValue('_')]public char PromptChar{get=>editor.PromptChar;set=>editor.PromptChar=value;}
    [DefaultValue(false)]public bool AsciiOnly{get=>editor.AsciiOnly;set=>editor.AsciiOnly=value;}
    [DefaultValue(false)]public bool ReadOnly{get=>editor.ReadOnly;set=>editor.ReadOnly=value;}
    [DefaultValue(MaskFormat.IncludeLiterals)]public MaskFormat TextMaskFormat{get=>editor.TextMaskFormat;set=>editor.TextMaskFormat=value;}
    [Browsable(false)]public bool MaskCompleted=>editor.MaskCompleted;
    [DefaultValue(8)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    [DefaultValue(false)]public bool Invalid{get=>invalid;set{invalid=value;Invalidate();}}
    public RTMaskedEdit()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(220,36);Controls.Add(editor);
        editor.TextChanged+=(_,e)=>OnTextChanged(e);editor.Enter+=(_,_)=>Invalidate();editor.Leave+=(_,_)=>Invalidate();RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=editor.BackColor=t.Surface;ForeColor=editor.ForeColor=t.Text;Invalidate();}
    protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);int pad=Math.Max(4,LogicalToDeviceUnits(10));editor.Bounds=new Rectangle(pad,Math.Max(0,(Height-editor.PreferredHeight)/2),Math.Max(1,Width-pad*2),editor.PreferredHeight);}
    protected override void OnPaintBackground(PaintEventArgs e){var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<1||rect.Height<1)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));using var b=new SolidBrush(t.Surface);using var pen=new Pen(invalid?p.Danger:ContainsFocus?t.Accent:t.Border,invalid||ContainsFocus?Math.Max(1,LogicalToDeviceUnits(2)):1);e.Graphics.FillPath(b,path);e.Graphics.DrawPath(pen,path);}
    protected override void OnEnter(EventArgs e){base.OnEnter(e);editor.Focus();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}