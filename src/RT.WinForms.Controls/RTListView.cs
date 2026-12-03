using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTListView:ListView
{
    [DefaultValue(true)]public bool AlternateRows{get;set;}=true;
    [DefaultValue(true)]public bool DrawGridLines{get;set;}=true;
    public RTListView()
    {
        DoubleBuffered=true;OwnerDraw=true;FullRowSelect=true;HideSelection=false;View=View.Details;BorderStyle=BorderStyle.None;
        DrawColumnHeader+=DrawHeader;DrawItem+=DrawRow;DrawSubItem+=DrawCell;RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Invalidate();}
    private void DrawHeader(object? sender,DrawListViewColumnHeaderEventArgs e)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;using var b=new SolidBrush(p.SurfaceAlt);e.Graphics.FillRectangle(b,e.Bounds);using var pen=new Pen(t.Border);e.Graphics.DrawLine(pen,e.Bounds.Left,e.Bounds.Bottom-1,e.Bounds.Right,e.Bounds.Bottom-1);
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(e.Header.TextAlign switch{HorizontalAlignment.Center=>TextFormatFlags.HorizontalCenter,HorizontalAlignment.Right=>TextFormatFlags.Right,_=>TextFormatFlags.Left})|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft:0);
        TextRenderer.DrawText(e.Graphics,e.Header.Text,Font,Rectangle.Inflate(e.Bounds,-7,0),t.Text,flags);
    }
    private void DrawRow(object? sender,DrawListViewItemEventArgs e)
    {
        if(View==View.Details)return;DrawBackground(e.Graphics,e.Bounds,e.ItemIndex,e.Item.Selected);var t=RTThemeManager.Current;var rect=Rectangle.Inflate(e.Bounds,-6,0);
        TextRenderer.DrawText(e.Graphics,e.Item.Text,Font,rect,t.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft:0));
        if(e.Item.Focused)ControlPaint.DrawFocusRectangle(e.Graphics,e.Bounds);
    }
    private void DrawCell(object? sender,DrawListViewSubItemEventArgs e)
    {
        DrawBackground(e.Graphics,e.Bounds,e.ItemIndex,e.Item.Selected);var t=RTThemeManager.Current;var rect=Rectangle.Inflate(e.Bounds,-6,0);
        if(e.ColumnIndex==0&&SmallImageList is not null&&e.Item.ImageIndex>=0&&e.Item.ImageIndex<SmallImageList.Images.Count)
        {
            var image=SmallImageList.Images[e.Item.ImageIndex];int y=e.Bounds.Top+(e.Bounds.Height-image.Height)/2;e.Graphics.DrawImage(image,e.Bounds.Left+5,y,image.Width,image.Height);rect.X+=image.Width+6;rect.Width-=image.Width+6;
        }
        var align=Columns.Count>e.ColumnIndex?Columns[e.ColumnIndex].TextAlign:HorizontalAlignment.Left;
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(align switch{HorizontalAlignment.Center=>TextFormatFlags.HorizontalCenter,HorizontalAlignment.Right=>TextFormatFlags.Right,_=>TextFormatFlags.Left})|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft:0);
        TextRenderer.DrawText(e.Graphics,e.SubItem.Text,Font,rect,e.Item.Selected?t.AccentText:t.Text,flags);
        if(DrawGridLines){using var pen=new Pen(t.Border);e.Graphics.DrawLine(pen,e.Bounds.Right-1,e.Bounds.Top,e.Bounds.Right-1,e.Bounds.Bottom);e.Graphics.DrawLine(pen,e.Bounds.Left,e.Bounds.Bottom-1,e.Bounds.Right,e.Bounds.Bottom-1);}
        if(e.ColumnIndex==0&&e.Item.Focused)ControlPaint.DrawFocusRectangle(e.Graphics,e.Item.Bounds);
    }
    private void DrawBackground(Graphics g,Rectangle bounds,int row,bool selected)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;Color c=selected?t.Accent:AlternateRows&&row%2==1?p.SurfaceAlt:t.Surface;using var b=new SolidBrush(c);g.FillRectangle(b,bounds);
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}