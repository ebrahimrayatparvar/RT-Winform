using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(TextChanged))]
public class RTMemoEdit:UserControl
{
    private readonly TextBox editor=new(){Multiline=true,BorderStyle=BorderStyle.None,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical};
    private int radius=8;private bool invalid;
    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]public override string Text{get=>editor?.Text??base.Text;set{if(editor is null)base.Text=value;else editor.Text=value;}}
    [DefaultValue(false)]public bool ReadOnly{get=>editor.ReadOnly;set=>editor.ReadOnly=value;}
    [DefaultValue(true)]public bool WordWrap{get=>editor.WordWrap;set=>editor.WordWrap=value;}
    [DefaultValue(ScrollBars.Vertical)]public ScrollBars ScrollBars{get=>editor.ScrollBars;set=>editor.ScrollBars=value;}
    [DefaultValue(false)]public bool AcceptsTab{get=>editor.AcceptsTab;set=>editor.AcceptsTab=value;}
    [DefaultValue(true)]public bool AcceptsReturn{get=>editor.AcceptsReturn;set=>editor.AcceptsReturn=value;}
    [DefaultValue(32767)]public int MaxLength{get=>editor.MaxLength;set=>editor.MaxLength=value;}
    [DefaultValue(8)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    [DefaultValue(false)]public bool Invalid{get=>invalid;set{invalid=value;Invalidate();}}
    public RTMemoEdit()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Padding=new Padding(10);Size=new Size(260,120);Controls.Add(editor);
        editor.TextChanged+=(_,e)=>OnTextChanged(e);editor.Enter+=(_,_)=>Invalidate();editor.Leave+=(_,_)=>Invalidate();RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=editor.BackColor=t.Surface;ForeColor=editor.ForeColor=t.Text;Invalidate();}
    protected override void OnPaintBackground(PaintEventArgs e){var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<1||rect.Height<1)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));using var b=new SolidBrush(t.Surface);using var pen=new Pen(invalid?p.Danger:ContainsFocus?t.Accent:t.Border,invalid||ContainsFocus?Math.Max(1,LogicalToDeviceUnits(2)):1);e.Graphics.FillPath(b,path);e.Graphics.DrawPath(pen,path);}
    protected override void OnEnter(EventArgs e){base.OnEnter(e);editor.Focus();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}