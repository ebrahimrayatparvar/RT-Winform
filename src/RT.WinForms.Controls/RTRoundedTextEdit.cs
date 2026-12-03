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
    private string prefixText="",suffixText="";
    private Image? prefixImage,suffixImage;
    private Rectangle prefixBounds,suffixBounds;
    [DefaultValue(8)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    [DefaultValue(typeof(Color),"Empty")]public Color BorderColor{get=>border;set{border=value;Invalidate();}}
    [DefaultValue(false)]public bool Invalid{get=>invalid;set{invalid=value;Invalidate();}}
    [DefaultValue("")]public string PlaceholderText{get=>editor.PlaceholderText;set=>editor.PlaceholderText=value;}
    [DefaultValue(false)]public bool ReadOnly{get=>editor.ReadOnly;set=>editor.ReadOnly=value;}
    [DefaultValue(false)]public bool UseSystemPasswordChar{get=>editor.UseSystemPasswordChar;set=>editor.UseSystemPasswordChar=value;}
    [DefaultValue(32767)]public int MaxLength{get=>editor.MaxLength;set=>editor.MaxLength=value;}
    [DefaultValue(CharacterCasing.Normal)]public CharacterCasing CharacterCasing{get=>editor.CharacterCasing;set=>editor.CharacterCasing=value;}
    [DefaultValue("")]public string PrefixText{get=>prefixText;set{prefixText=value??"";PerformLayout();Invalidate();}}
    [DefaultValue("")]public string SuffixText{get=>suffixText;set{suffixText=value??"";PerformLayout();Invalidate();}}
    [DefaultValue(null)]public Image? PrefixImage{get=>prefixImage;set{prefixImage=value;PerformLayout();Invalidate();}}
    [DefaultValue(null)]public Image? SuffixImage{get=>suffixImage;set{suffixImage=value;PerformLayout();Invalidate();}}
    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override string Text{get=>editor?.Text??base.Text;set{if(editor is null)base.Text=value;else editor.Text=value;}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public int SelectionStart{get=>editor.SelectionStart;set=>editor.SelectionStart=value;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public int SelectionLength{get=>editor.SelectionLength;set=>editor.SelectionLength=value;}
    public event EventHandler? PrefixClick;
    public event EventHandler? SuffixClick;
    public RTRoundedTextEdit()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        Size=new Size(220,36);Cursor=Cursors.IBeam;Controls.Add(editor);editor.TextChanged+=(_,e)=>OnTextChanged(e);editor.Enter+=(_,_)=>Invalidate();editor.Leave+=(_,_)=>Invalidate();
        editor.KeyDown+=(_,e)=>OnKeyDown(e);RTThemeManager.Changed+=Changed;ApplyTheme();
    }
    public void SelectAll()=>editor.SelectAll();
    public void Clear()=>editor.Clear();
    public void AppendText(string text)=>editor.AppendText(text);
    private void Changed(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;editor.BackColor=t.Surface;editor.ForeColor=t.Text;Invalidate();}
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);if(editor is null)return;int pad=Math.Max(4,LogicalToDeviceUnits(10)),icon=Math.Min(LogicalToDeviceUnits(18),Math.Max(12,Height-12));
        int left=pad,right=Width-pad;bool rtl=RightToLeft==RightToLeft.Yes;
        int PrefixWidth(){if(prefixImage is not null)return icon+6;if(prefixText.Length>0)return TextRenderer.MeasureText(prefixText,Font).Width+6;return 0;}
        int SuffixWidth(){if(suffixImage is not null)return icon+6;if(suffixText.Length>0)return TextRenderer.MeasureText(suffixText,Font).Width+6;return 0;}
        int pw=PrefixWidth(),sw=SuffixWidth();
        if(!rtl){prefixBounds=new Rectangle(left,(Height-icon)/2,pw,icon);left+=pw;suffixBounds=new Rectangle(Math.Max(left,right-sw),(Height-icon)/2,sw,icon);right-=sw;}
        else{suffixBounds=new Rectangle(left,(Height-icon)/2,sw,icon);left+=sw;prefixBounds=new Rectangle(Math.Max(left,right-pw),(Height-icon)/2,pw,icon);right-=pw;}
        editor.RightToLeft=RightToLeft;editor.Bounds=new Rectangle(left,Math.Max(0,(Height-editor.PreferredHeight)/2),Math.Max(1,right-left),editor.PreferredHeight);
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var palette=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<=0||rect.Height<=0)return;
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));using var brush=new SolidBrush(t.Surface);e.Graphics.FillPath(brush,path);
        using var pen=new Pen(invalid?palette.Danger:ContainsFocus?t.Accent:border.IsEmpty?t.Border:border,invalid||ContainsFocus?Math.Max(1,LogicalToDeviceUnits(2)):1);e.Graphics.DrawPath(pen,path);
        DrawAdornment(e.Graphics,prefixBounds,prefixText,prefixImage,t.Text);DrawAdornment(e.Graphics,suffixBounds,suffixText,suffixImage,t.Text);
    }
    private void DrawAdornment(Graphics g,Rectangle bounds,string text,Image? image,Color color)
    {
        if(bounds.Width<=0)return;if(image is not null){int d=Math.Min(bounds.Height,image.Height);g.DrawImage(image,new Rectangle(bounds.X+(bounds.Width-d)/2,bounds.Y+(bounds.Height-d)/2,d,d));}
        else if(text.Length>0)TextRenderer.DrawText(g,text,Font,bounds,color,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    }
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;if(prefixBounds.Contains(e.Location)&&prefixBounds.Width>0)PrefixClick?.Invoke(this,EventArgs.Empty);else if(suffixBounds.Contains(e.Location)&&suffixBounds.Width>0)SuffixClick?.Invoke(this,EventArgs.Empty);else editor.Focus();}
    protected override void OnEnter(EventArgs e){base.OnEnter(e);editor.Focus();}
    protected override void OnRightToLeftChanged(EventArgs e){base.OnRightToLeftChanged(e);PerformLayout();Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}