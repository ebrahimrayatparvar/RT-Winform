using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(CheckedChanged))]
public class RTChip:Control
{
    private bool isChecked;private bool hoverClose;
    [DefaultValue(false)]public bool Checkable{get;set;}
    [DefaultValue(false)]public bool Checked{get=>isChecked;set{if(isChecked==value)return;isChecked=value;Invalidate();CheckedChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(false)]public bool ShowCloseButton{get;set;}
    public event EventHandler? CheckedChanged;
    public event EventHandler? CloseClicked;
    public RTChip(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);AutoSize=false;Size=new Size(100,30);Cursor=Cursors.Hand;RTThemeManager.Changed+=Changed;}
    private Rectangle CloseBounds=>new(Width-28,0,28,Height);
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);bool next=ShowCloseButton&&CloseBounds.Contains(e.Location);if(next!=hoverClose){hoverClose=next;Invalidate();}}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hoverClose=false;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button!=MouseButtons.Left)return;if(ShowCloseButton&&CloseBounds.Contains(e.Location)){CloseClicked?.Invoke(this,EventArgs.Empty);return;}if(Checkable)Checked=!Checked;}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);var r=Rectangle.Inflate(ClientRectangle,-1,-1);Color fill=Checked?t.Accent:p.SurfaceAlt,fg=Checked?t.AccentText:t.Text;RTRenderer.Fill(e.Graphics,r,r.Height/2,fill,fill);using var pen=new Pen(Checked?t.Accent:t.Border);using var path=RTRenderer.Rounded(r,r.Height/2);e.Graphics.DrawPath(pen,path);
        var textRect=new Rectangle(10,0,Width-(ShowCloseButton?38:20),Height);TextRenderer.DrawText(e.Graphics,Text,Font,textRect,fg,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.Right:TextFormatFlags.Left));
        if(ShowCloseButton)TextRenderer.DrawText(e.Graphics,"×",Font,CloseBounds,hoverClose?p.Danger:fg,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}