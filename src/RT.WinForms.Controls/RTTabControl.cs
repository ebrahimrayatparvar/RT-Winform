using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTTabControl:TabControl
{
    public RTTabControl()
    {
        DrawMode=TabDrawMode.OwnerDrawFixed;SizeMode=TabSizeMode.Fixed;ItemSize=new Size(130,38);Padding=new Point(16,6);
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;foreach(TabPage p in TabPages){p.BackColor=t.Surface;p.ForeColor=t.Text;}Invalidate();}
    protected override void OnControlAdded(ControlEventArgs e){base.OnControlAdded(e);if(e.Control is TabPage p){p.BackColor=RTThemeManager.Current.Surface;p.ForeColor=RTThemeManager.Current.Text;}}
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=TabPages.Count)return;var t=RTThemeManager.Current;var palette=RTThemeManager.Profile.Palette;var rect=GetTabRect(e.Index);bool selected=SelectedIndex==e.Index;
        using var bg=new SolidBrush(selected?palette.Hover:t.Surface);e.Graphics.FillRectangle(bg,rect);
        if(selected){using var accent=new SolidBrush(t.Accent);e.Graphics.FillRectangle(accent,new Rectangle(rect.Left+8,rect.Bottom-3,Math.Max(1,rect.Width-16),3));}
        var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;if(RightToLeft==RightToLeft.Yes)flags|=TextFormatFlags.RightToLeft;
        TextRenderer.DrawText(e.Graphics,TabPages[e.Index].Text,Font,rect,selected?t.Accent:t.Text,flags);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}