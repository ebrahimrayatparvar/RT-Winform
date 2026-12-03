using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(TextChanged))]
public class RTRoundedTextEdit:UserControl
{
    private readonly TextBox editor=new(){BorderStyle=BorderStyle.None};
    private int radius=8;
    private Color border=Color.Empty;
    private bool invalid;
    public RTRoundedTextEdit(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(220,36);Controls.Add(editor);editor.TextChanged+=(_,e)=>OnTextChanged(e);editor.Enter+=(_,_)=>Invalidate();editor.Leave+=(_,_)=>Invalidate();RTThemeManager.Changed+=Changed;ApplyTheme();}
    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]public override string Text{get=>editor?.Text??base.Text;set{if(editor is null)base.Text=value;else editor.Text=value;}}
    [DefaultValue(8)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    [DefaultValue(typeof(Color),"Empty")]public Color BorderColor{get=>border;set{border=value;Invalidate();}}
    [DefaultValue(false)]public bool Invalid{get=>invalid;set{invalid=value;Invalidate();}}
    [DefaultValue("")]public string PlaceholderText{get=>editor.PlaceholderText;set=>editor.PlaceholderText=value;}
    [DefaultValue(false)]public bool ReadOnly{get=>editor.ReadOnly;set=>editor.ReadOnly=value;}
    [DefaultValue(false)]public bool UseSystemPasswordChar{get=>editor.UseSystemPasswordChar;set=>editor.UseSystemPasswordChar=value;}
    private void Changed(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;editor.BackColor=t.Surface;editor.ForeColor=t.Text;Invalidate();}
    protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);if(editor is null)return;int pad=Math.Max(4,LogicalToDeviceUnits(10));editor.Bounds=new Rectangle(pad,Math.Max(0,(Height-editor.PreferredHeight)/2),Math.Max(1,Width-pad*2),editor.PreferredHeight);}
    protected override void OnPaintBackground(PaintEventArgs e){var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<=0||rect.Height<=0)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));using var brush=new SolidBrush(t.Surface);e.Graphics.FillPath(brush,path);using var pen=new Pen(invalid?Color.Firebrick:ContainsFocus?t.Accent:border.IsEmpty?t.Border:border);e.Graphics.DrawPath(pen,path);}
    protected override void OnEnter(EventArgs e){base.OnEnter(e);editor.Focus();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}