using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public enum RTAvatarStatus{None,Online,Away,Busy,Offline}
public class RTAvatar:Control
{
    private Image? image;private string initials="RT";
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Image{get=>image;set{if(ReferenceEquals(image,value))return;image?.Dispose();image=value is null?null:new Bitmap(value);Invalidate();}}
    [DefaultValue("RT")]public string Initials{get=>initials;set{initials=value??string.Empty;Invalidate();}}
    [DefaultValue(RTAvatarStatus.None)]public RTAvatarStatus Status{get;set;}
    public RTAvatar(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Size=new Size(56,56);RTThemeManager.Changed+=Changed;}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;int d=Math.Max(1,Math.Min(Width,Height)-4);var r=new Rectangle((Width-d)/2,(Height-d)/2,d,d);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path=new System.Drawing.Drawing2D.GraphicsPath();path.AddEllipse(r);var state=e.Graphics.Save();e.Graphics.SetClip(path);
        if(image is not null)e.Graphics.DrawImage(image,r);else{using var b=new SolidBrush(t.Accent);e.Graphics.FillEllipse(b,r);TextRenderer.DrawText(e.Graphics,Initials,Font,r,t.AccentText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);}
        e.Graphics.Restore(state);using(var pen=new Pen(t.Border))e.Graphics.DrawEllipse(pen,r);
        if(Status!=RTAvatarStatus.None){int s=Math.Max(10,d/4);var sr=new Rectangle(r.Right-s,r.Bottom-s,s,s);Color c=Status switch{RTAvatarStatus.Online=>Color.FromArgb(22,163,74),RTAvatarStatus.Away=>Color.FromArgb(217,119,6),RTAvatarStatus.Busy=>Color.FromArgb(220,38,38),_=>Color.Gray};using var sb=new SolidBrush(c);using var sp=new Pen(t.Surface,2);e.Graphics.FillEllipse(sb,sr);e.Graphics.DrawEllipse(sp,sr);}
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;image?.Dispose();image=null;}base.Dispose(disposing);}
}