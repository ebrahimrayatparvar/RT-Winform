using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTBadge:Control
{
    private Color badgeColor=Color.Empty;
    [DefaultValue(typeof(Color),"Empty")]public Color BadgeColor{get=>badgeColor;set{badgeColor=value;Invalidate();}}
    public RTBadge(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Size=new Size(90,26);Text="New";RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var t=RTThemeManager.Current;var b=Rectangle.Inflate(ClientRectangle,-1,-1);if(b.Width<=0||b.Height<=0)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;var color=badgeColor.IsEmpty?t.Accent:badgeColor;RTRenderer.Fill(e.Graphics,b,b.Height/2,color,color);TextRenderer.DrawText(e.Graphics,Text,Font,b,t.AccentText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}