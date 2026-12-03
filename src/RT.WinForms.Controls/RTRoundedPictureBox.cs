using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTRoundedPictureBox:Control
{
    private Image? image;private int radius=12;private PictureBoxSizeMode sizeMode=PictureBoxSizeMode.Zoom;
    [DefaultValue(null)]public Image? Image{get=>image;set{image=value;Invalidate();}}
    [DefaultValue(12)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    [DefaultValue(PictureBoxSizeMode.Zoom)]public PictureBoxSizeMode SizeMode{get=>sizeMode;set{sizeMode=value;Invalidate();}}
    [DefaultValue(true)]public bool ShowBorder{get;set;}=true;
    public RTRoundedPictureBox(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Size=new Size(180,120);RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<1||rect.Height<1)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));var old=e.Graphics.Clip;e.Graphics.SetClip(path);
        if(image is not null){var target=Target(rect,image.Size,sizeMode);e.Graphics.DrawImage(image,target);}else{using var fill=new SolidBrush(RTThemeManager.Profile.Palette.SurfaceAlt);e.Graphics.FillPath(fill,path);}
        e.Graphics.Clip=old;if(ShowBorder){using var pen=new Pen(t.Border);e.Graphics.DrawPath(pen,path);}
    }
    private static Rectangle Target(Rectangle bounds,Size image,PictureBoxSizeMode mode)
    {
        if(image.Width<=0||image.Height<=0)return bounds;
        if(mode==PictureBoxSizeMode.StretchImage)return bounds;
        if(mode==PictureBoxSizeMode.CenterImage)return new Rectangle(bounds.X+(bounds.Width-image.Width)/2,bounds.Y+(bounds.Height-image.Height)/2,image.Width,image.Height);
        if(mode==PictureBoxSizeMode.Normal)return new Rectangle(bounds.Location,image);
        double scale=mode==PictureBoxSizeMode.Zoom?Math.Min((double)bounds.Width/image.Width,(double)bounds.Height/image.Height):1;int w=(int)Math.Round(image.Width*scale),h=(int)Math.Round(image.Height*scale);return new Rectangle(bounds.X+(bounds.Width-w)/2,bounds.Y+(bounds.Height-h)/2,w,h);
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}
