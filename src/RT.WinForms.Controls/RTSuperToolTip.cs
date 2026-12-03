using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public sealed record RTSuperToolTipContent(string Title,string Text,string? Shortcut=null,Image? Icon=null);

public sealed class RTSuperToolTipProvider:Component
{
    private sealed class Attachment
    {
        public required Control Control;
        public required RTSuperToolTipContent Content;
        public EventHandler? Enter;
        public EventHandler? Leave;
        public EventHandler? Disposed;
    }

    private readonly Dictionary<Control,Attachment> attachments=new();
    private readonly System.Windows.Forms.Timer showTimer=new(){Interval=500};
    private readonly System.Windows.Forms.Timer hideTimer=new(){Interval=120};
    private Control? pending;
    private ToolStripDropDown? popup;

    [DefaultValue(500)]public int InitialDelay{get=>showTimer.Interval;set=>showTimer.Interval=Math.Clamp(value,50,10000);}
    [DefaultValue(120)]public int HideDelay{get=>hideTimer.Interval;set=>hideTimer.Interval=Math.Clamp(value,0,5000);}
    [DefaultValue(420)]public int MaximumWidth{get;set;}=420;

    public RTSuperToolTipProvider()
    {
        showTimer.Tick+=(_,_)=>{showTimer.Stop();if(pending is not null&&attachments.TryGetValue(pending,out var a))ShowNow(a);};
        hideTimer.Tick+=(_,_)=>{hideTimer.Stop();Hide();};
        RTThemeManager.Changed+=ThemeChanged;
    }

    public void SetToolTip(Control control,RTSuperToolTipContent? content)
    {
        ArgumentNullException.ThrowIfNull(control);
        Remove(control);if(content is null)return;
        var a=new Attachment{Control=control,Content=content};
        a.Enter=(_,_)=>ScheduleShow(control);a.Leave=(_,_)=>ScheduleHide();a.Disposed=(_,_)=>Remove(control);
        control.MouseEnter+=a.Enter;control.MouseLeave+=a.Leave;control.Disposed+=a.Disposed;attachments.Add(control,a);
    }

    public RTSuperToolTipContent? GetToolTip(Control control)=>attachments.TryGetValue(control,out var a)?a.Content:null;

    public void Remove(Control control)
    {
        if(!attachments.Remove(control,out var a))return;
        if(a.Enter is not null)control.MouseEnter-=a.Enter;if(a.Leave is not null)control.MouseLeave-=a.Leave;if(a.Disposed is not null)control.Disposed-=a.Disposed;
        if(ReferenceEquals(pending,control)){pending=null;showTimer.Stop();}
    }

    private void ScheduleShow(Control control){hideTimer.Stop();pending=control;showTimer.Stop();showTimer.Start();}
    private void ScheduleHide(){showTimer.Stop();pending=null;hideTimer.Stop();if(HideDelay==0)Hide();else hideTimer.Start();}

    private void ShowNow(Attachment attachment)
    {
        Hide();if(attachment.Control.IsDisposed||!attachment.Control.Visible)return;
        var panel=new TooltipPanel(attachment.Content,MaximumWidth);
        var host=new ToolStripControlHost(panel){Margin=Padding.Empty,Padding=Padding.Empty,AutoSize=false,Size=panel.Size};
        popup=new ToolStripDropDown{Padding=Padding.Empty,Margin=Padding.Empty,AutoSize=false,Size=panel.Size,DropShadowEnabled=true};
        popup.Items.Add(host);
        popup.MouseEnter+=(_,_)=>hideTimer.Stop();popup.MouseLeave+=(_,_)=>ScheduleHide();
        Point screen=attachment.Control.PointToScreen(new Point(0,attachment.Control.Height+6));var area=Screen.FromControl(attachment.Control).WorkingArea;
        int x=Math.Clamp(screen.X,area.Left,Math.Max(area.Left,area.Right-popup.Width)),y=screen.Y;
        if(y+popup.Height>area.Bottom)y=attachment.Control.PointToScreen(Point.Empty).Y-popup.Height-6;
        popup.Show(new Point(x,Math.Max(area.Top,y)));
    }

    private void ThemeChanged(object? s,EventArgs e){if(popup?.Visible==true&&pending is not null&&attachments.TryGetValue(pending,out var a))ShowNow(a);}
    public void Hide(){popup?.Close();popup?.Dispose();popup=null;}

    protected override void Dispose(bool disposing)
    {
        if(disposing){RTThemeManager.Changed-=ThemeChanged;foreach(var c in attachments.Keys.ToArray())Remove(c);showTimer.Dispose();hideTimer.Dispose();Hide();}
        base.Dispose(disposing);
    }

    private sealed class TooltipPanel:Control
    {
        private readonly RTSuperToolTipContent content;
        public TooltipPanel(RTSuperToolTipContent content,int maxWidth)
        {
            this.content=content;SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            Font=SystemFonts.MessageBoxFont;int icon=content.Icon is null?0:44;
            var title=TextRenderer.MeasureText(content.Title,Font,new Size(Math.Max(120,maxWidth-icon-30),0),TextFormatFlags.WordBreak);
            using var bold=new Font(Font,FontStyle.Bold);
            title=TextRenderer.MeasureText(content.Title,bold,new Size(Math.Max(120,maxWidth-icon-30),0),TextFormatFlags.WordBreak);
            var body=TextRenderer.MeasureText(content.Text,Font,new Size(Math.Max(120,maxWidth-icon-30),0),TextFormatFlags.WordBreak);
            int width=Math.Min(maxWidth,Math.Max(220,Math.Max(title.Width,body.Width)+icon+28)),height=Math.Max(icon,title.Height+body.Height+10)+(string.IsNullOrEmpty(content.Shortcut)?0:22)+24;
            Size=new Size(width,height);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(t.Surface);
            using var border=new Pen(t.Border);e.Graphics.DrawRectangle(border,0,0,Width-1,Height-1);
            int x=14,y=12;if(content.Icon is not null){e.Graphics.DrawImage(content.Icon,new Rectangle(x,y,32,32));x+=44;}
            using var bold=new Font(Font,FontStyle.Bold);var titleRect=new Rectangle(x,y,Width-x-14,24);TextRenderer.DrawText(e.Graphics,content.Title,bold,titleRect,t.Text,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
            y+=28;var bodyRect=new Rectangle(x,y,Width-x-14,Height-y-(string.IsNullOrEmpty(content.Shortcut)?12:32));TextRenderer.DrawText(e.Graphics,content.Text,Font,bodyRect,p.MutedText,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
            if(!string.IsNullOrEmpty(content.Shortcut)){var r=new Rectangle(x,Height-28,Width-x-14,20);TextRenderer.DrawText(e.Graphics,content.Shortcut,Font,r,t.Accent,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);}
        }
    }
}

public static class RTPopupContainer
{
    public static ToolStripDropDown Show(Control owner,Control content,bool matchOwnerWidth=false,int offset=4)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(content);
        if(content.Parent is not null)content.Parent.Controls.Remove(content);
        int width=matchOwnerWidth?Math.Max(owner.Width,content.Width):content.Width;
        var host=new ToolStripControlHost(content){Margin=Padding.Empty,Padding=Padding.Empty,AutoSize=false,Size=new Size(width,content.Height)};
        var popup=new ToolStripDropDown{Padding=Padding.Empty,Margin=Padding.Empty,AutoSize=false,Size=host.Size,DropShadowEnabled=true};popup.Items.Add(host);
        Point p=owner.PointToScreen(new Point(0,owner.Height+offset));var area=Screen.FromControl(owner).WorkingArea;
        int x=owner.RightToLeft==RightToLeft.Yes?p.X+owner.Width-popup.Width:p.X;x=Math.Clamp(x,area.Left,Math.Max(area.Left,area.Right-popup.Width));
        int y=p.Y;if(y+popup.Height>area.Bottom)y=owner.PointToScreen(Point.Empty).Y-popup.Height-offset;
        popup.Show(new Point(x,Math.Max(area.Top,y)));return popup;
    }
}