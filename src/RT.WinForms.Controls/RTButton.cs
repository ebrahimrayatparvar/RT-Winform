using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public enum RTButtonShape { Rectangle, Rounded, Pill, Circle }
public enum RTButtonStyle { Primary, Outline, Flat }
[Designer("RTControlDesigner")]
public class RTButton : Button
{
    private int radius = -1;
    private RTButtonShape shape = RTButtonShape.Rounded;
    private RTButtonStyle style;
    private bool hover, pressed;
    private Color gradientEnd = Color.Empty;
    private int borderThickness = 1;
    private bool loading;
    private string loadingText="Working…";
    private bool showLoadingText=true;
    private float loadingAngle;
    private readonly System.Windows.Forms.Timer loadingTimer=new(){Interval=50};
    private string badgeText = string.Empty;
    [Category("RT Appearance"),DefaultValue(typeof(Color),"Empty")] public Color GradientEnd { get=>gradientEnd; set {gradientEnd=value;Invalidate();} }
    [Category("RT Appearance"),DefaultValue(1)] public int BorderThickness { get=>borderThickness; set {borderThickness=Math.Clamp(value,0,8);Invalidate();} }
    [Category("RT Appearance"),DefaultValue(false)] public bool Loading { get=>loading; set {if(loading==value)return;loading=value;UpdateLoadingTimer();Invalidate();} }
    [Category("RT Appearance"),DefaultValue("Working…")] public string LoadingText { get=>loadingText; set {loadingText=value??string.Empty;Invalidate();} }
    [Category("RT Appearance"),DefaultValue(true)] public bool ShowLoadingText { get=>showLoadingText; set {showLoadingText=value;Invalidate();} }
    [Category("RT Appearance"),DefaultValue("")] public string BadgeText { get=>badgeText; set {badgeText=value??string.Empty;Invalidate();} }
    protected override void OnClick(EventArgs e) { if(!loading)base.OnClick(e); }
    [Category("RT Appearance"), DefaultValue(-1)] public int CornerRadius { get => radius; set { radius = Math.Max(-1,value); UpdateRegion(); Invalidate(); } }
    [Category("RT Appearance"), DefaultValue(RTButtonShape.Rounded)] public RTButtonShape Shape { get => shape; set { shape=value; UpdateRegion(); Invalidate(); } }
    [Category("RT Appearance"), DefaultValue(RTButtonStyle.Primary)] public RTButtonStyle VisualStyle { get => style; set { style=value; Invalidate(); } }
    public RTButton() { loadingTimer.Tick+=(_,_)=>{loadingAngle=(loadingAngle+24)%360;Invalidate();};SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor,true); BackColor=Color.Transparent; FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0; Size=new Size(140,40); RTThemeManager.Changed += ThemeChanged; UpdateRegion(); }
    private void ThemeChanged(object? s, EventArgs e) { UpdateRegion(); Invalidate(); }
    protected override void OnResize(EventArgs e) { base.OnResize(e); UpdateRegion(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); UpdateRegion();UpdateLoadingTimer(); }
    private void UpdateRegion()
    {
        if(Width<=0||Height<=0||shape==RTButtonShape.Rectangle){var old=Region;Region=null;old?.Dispose();return;}
        var rect=new Rectangle(0,0,Width,Height);
        if(shape==RTButtonShape.Circle){int d=Math.Min(Width,Height);rect=new Rectangle((Width-d)/2,(Height-d)/2,d,d);}
        int logical=radius<0?RTThemeManager.Current.Radius:radius;
        int r=shape is RTButtonShape.Pill or RTButtonShape.Circle?Math.Min(rect.Width,rect.Height)/2:LogicalToDeviceUnits(logical);
        using var path=Rounded(rect,r);var next=new Region(path);var previous=Region;Region=next;previous?.Dispose();
    }
    private void UpdateLoadingTimer(){if(loading&&Enabled&&Visible&&IsHandleCreated)loadingTimer.Start();else loadingTimer.Stop();}
    protected override void OnVisibleChanged(EventArgs e){base.OnVisibleChanged(e);UpdateLoadingTimer();}
    protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);UpdateLoadingTimer();}
    protected override void OnHandleDestroyed(EventArgs e){loadingTimer.Stop();base.OnHandleDestroyed(e);}
    protected override void Dispose(bool disposing) { if(disposing){RTThemeManager.Changed -= ThemeChanged;loadingTimer.Stop();loadingTimer.Dispose();} base.Dispose(disposing); }
    protected override void OnMouseEnter(EventArgs e) { hover=true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { hover=false; pressed=false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { pressed=e.Button==MouseButtons.Left; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { pressed=false; Invalidate(); base.OnMouseUp(e); }
    protected override void OnMouseCaptureChanged(EventArgs e) { pressed=false; Invalidate(); base.OnMouseCaptureChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width<2 || Height<2) return;
        var t=RTThemeManager.Current; var g=e.Graphics; g.SmoothingMode=SmoothingMode.AntiAlias;
        var rect=new Rectangle(1,1,Width-2,Height-2);
        if(shape==RTButtonShape.Circle) { int d=Math.Min(rect.Width,rect.Height); rect=new Rectangle((Width-d)/2,(Height-d)/2,d,d); }
        int r=shape switch { RTButtonShape.Rectangle=>0, RTButtonShape.Pill or RTButtonShape.Circle=>Math.Min(rect.Width,rect.Height)/2, _=>(int)Math.Round((radius<0?t.Radius:radius)*DeviceDpi/96d) };
        using var path=Rounded(rect,r); bool primary=style==RTButtonStyle.Primary;
        Color fill=primary?t.Accent:t.Surface; Color fg=primary?t.AccentText:t.Text;
        if(!Enabled) { fill=t.Surface; fg=SystemColors.GrayText; } else if(pressed) fill=ControlPaint.Dark(fill,.15f); else if(hover) fill=ControlPaint.Light(fill,.12f);
        using Brush b=Enabled && !gradientEnd.IsEmpty && primary && rect.Width>0 && rect.Height>0 ? new LinearGradientBrush(rect,fill,gradientEnd,90f) : new SolidBrush(fill); if(style!=RTButtonStyle.Flat || hover || pressed) g.FillPath(b,path);
        if(style==RTButtonStyle.Outline && borderThickness>0) { using var pen=new Pen(t.Border,Math.Max(1,LogicalToDeviceUnits(borderThickness))); g.DrawPath(pen,path); }
        var content=Rectangle.Inflate(rect,-8,-4); if(content.Width<=0 || content.Height<=0) return;
        var textRect=content;
        if(loading)
        {
            int spinner=Math.Min(LogicalToDeviceUnits(16),Math.Min(content.Width,content.Height));if(spinner>=8)
            {
                bool rtl=RightToLeft==RightToLeft.Yes;int sx=showLoadingText?(rtl?content.Right-spinner:content.Left):content.Left+(content.Width-spinner)/2;
                int sy=content.Top+(content.Height-spinner)/2;var sr=new Rectangle(sx,sy,spinner,spinner);
                using var track=new Pen(Color.FromArgb(70,fg),Math.Max(2,LogicalToDeviceUnits(2)));using var active=new Pen(fg,Math.Max(2,LogicalToDeviceUnits(2))){StartCap=LineCap.Round,EndCap=LineCap.Round};
                g.DrawEllipse(track,sr);g.DrawArc(active,sr,loadingAngle,105);
                if(showLoadingText){int reserve=spinner+LogicalToDeviceUnits(7);if(rtl)textRect.Width-=reserve;else{textRect.X+=reserve;textRect.Width-=reserve;}}
            }
        }
        else if(Image is { } image) {
            int w=Math.Min(image.Width,content.Width), h=Math.Min(image.Height,content.Height); int gap=4;
            var relation=TextImageRelation;
            if(RightToLeft==RightToLeft.Yes) relation=relation switch { TextImageRelation.ImageBeforeText=>TextImageRelation.TextBeforeImage, TextImageRelation.TextBeforeImage=>TextImageRelation.ImageBeforeText,_=>relation };
            int x=content.X+(content.Width-w)/2, y=content.Y+(content.Height-h)/2;
            switch(relation) { case TextImageRelation.ImageBeforeText: x=content.Left; textRect.X+=w+gap; textRect.Width-=w+gap; break; case TextImageRelation.TextBeforeImage: x=content.Right-w; textRect.Width-=w+gap; break; case TextImageRelation.ImageAboveText: y=content.Top; textRect.Y+=h+gap; textRect.Height-=h+gap; break; case TextImageRelation.TextAboveImage: y=content.Bottom-h; textRect.Height-=h+gap; break; default: x=ImageAlign.ToString().EndsWith("Left")?content.Left:ImageAlign.ToString().EndsWith("Right")?content.Right-w:x; y=ImageAlign.ToString().StartsWith("Top")?content.Top:ImageAlign.ToString().StartsWith("Bottom")?content.Bottom-h:y; break; }
            g.DrawImage(image,new Rectangle(x,y,w,h));
        }
        var a=TextAlign.ToString(); var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis| (a.EndsWith("Left")?TextFormatFlags.Left:a.EndsWith("Right")?TextFormatFlags.Right:TextFormatFlags.HorizontalCenter) | (a.StartsWith("Top")?TextFormatFlags.Top:a.StartsWith("Bottom")?TextFormatFlags.Bottom:TextFormatFlags.VerticalCenter);
        if(RightToLeft==RightToLeft.Yes) flags|=TextFormatFlags.RightToLeft;
        if(textRect.Width>0 && textRect.Height>0&&(!loading||showLoadingText)) TextRenderer.DrawText(g,loading?loadingText:Text,Font,textRect,fg,flags);
        if(!string.IsNullOrEmpty(badgeText)) { var size=TextRenderer.MeasureText(g,badgeText,Font);int bw=Math.Min(rect.Width, size.Width+8),bh=Math.Min(rect.Height,size.Height+2);var badge=new Rectangle(RightToLeft==RightToLeft.Yes?rect.Left:rect.Right-bw,rect.Top,bw,bh);RTRenderer.Fill(g,badge,bh/2,Color.Firebrick,Color.Firebrick);TextRenderer.DrawText(g,badgeText,Font,badge,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis); }
        if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(rect,-4,-4),fg,fill);
    }
    private static GraphicsPath Rounded(Rectangle b,int r) { var p=new GraphicsPath(); int d=Math.Min(Math.Min(b.Width,b.Height),Math.Max(0,r*2)); if(d<=0) p.AddRectangle(b); else { p.AddArc(b.Left,b.Top,d,d,180,90); p.AddArc(b.Right-d,b.Top,d,d,270,90); p.AddArc(b.Right-d,b.Bottom-d,d,d,0,90); p.AddArc(b.Left,b.Bottom-d,d,d,90,90); } p.CloseFigure(); return p; }
}