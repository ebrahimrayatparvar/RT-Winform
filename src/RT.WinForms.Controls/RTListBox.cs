using RT.WinForms.Core;
namespace RT.WinForms.Controls;
/// <summary>Theme-aware owner-drawn ListBox retaining standard selection and data-binding behavior.</summary>
public class RTListBox:ListBox
{
    public RTListBox(){DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=Math.Max(24,Font.Height+9);BorderStyle=BorderStyle.FixedSingle;ApplyTheme();RTThemeManager.Changed+=ThemeChanged;}
    private void ThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Invalidate();}
    protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ItemHeight=Math.Max(24,Font.Height+9);}
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if(e.Index<0)return;var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;bool selected=(e.State&DrawItemState.Selected)!=0;
        using var bg=new SolidBrush(selected?t.Accent:(e.Index%2==1?p.SurfaceAlt:t.Surface));e.Graphics.FillRectangle(bg,e.Bounds);
        string text=GetItemText(Items[e.Index]);var rect=Rectangle.Inflate(e.Bounds,-8,0);var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
        TextRenderer.DrawText(e.Graphics,text,Font,rect,selected?t.AccentText:t.Text,flags);if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}