using System.ComponentModel;
using System.Runtime.InteropServices;
using RT.WinForms.Controls;
using RT.WinForms.Core;
namespace RT.WinForms.Navigation;
public class RTModernForm:Form
{
    private readonly RTPanel titleBar=new(){Dock=DockStyle.Top,Height=44};
    private readonly RTLabel caption=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,0,0)};
    private readonly RTButton close=new(){Text="×",Dock=DockStyle.Right,Width=46,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton maximize=new(){Text="□",Dock=DockStyle.Right,Width=46,VisualStyle=RTButtonStyle.Flat};
    private readonly RTButton minimize=new(){Text="—",Dock=DockStyle.Right,Width=46,VisualStyle=RTButtonStyle.Flat};
    private int titleBarHeight=44;
    [DefaultValue(44)]public int TitleBarHeight{get=>titleBarHeight;set{titleBarHeight=Math.Max(30,value);titleBar.Height=titleBarHeight;}}
    [DefaultValue(true)]public bool AllowMaximize{get=>maximize.Visible;set=>maximize.Visible=value;}
    [DefaultValue(true)]public bool AllowMinimize{get=>minimize.Visible;set=>minimize.Visible=value;}
    [Browsable(false)]public Control TitleBar=>titleBar;
    public RTModernForm()
    {
        FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.Dpi;Padding=new Padding(1);MinimumSize=new Size(320,180);
        titleBar.BorderThickness=0;titleBar.Controls.Add(caption);titleBar.Controls.Add(minimize);titleBar.Controls.Add(maximize);titleBar.Controls.Add(close);Controls.Add(titleBar);titleBar.BringToFront();
        close.Click+=(_,_)=>Close();minimize.Click+=(_,_)=>WindowState=FormWindowState.Minimized;maximize.Click+=(_,_)=>ToggleMaximize();
        titleBar.MouseDown+=Drag;caption.MouseDown+=Drag;caption.DoubleClick+=(_,_)=>ToggleMaximize();TextChanged+=(_,_)=>caption.Text=Text;
        RTThemeManager.Changed+=ThemeChanged;ThemeChanged(null,EventArgs.Empty);
    }
    private void ToggleMaximize(){if(!AllowMaximize)return;WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;maximize.Text=WindowState==FormWindowState.Maximized?"❐":"□";}
    private void Drag(object? s,MouseEventArgs e){if(e.Button!=MouseButtons.Left||WindowState==FormWindowState.Maximized)return;ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);}
    private void ThemeChanged(object? s,EventArgs e)
    {
        var t=RTThemeManager.Current;BackColor=t.Border;ForeColor=t.Text;titleBar.BackColor=t.Surface;caption.BackColor=t.Surface;caption.ForeColor=t.Text;close.BackColor=maximize.BackColor=minimize.BackColor=Color.Transparent;Invalidate();
    }
    protected override void OnControlAdded(ControlEventArgs e){base.OnControlAdded(e);if(titleBar is not null&&e.Control!=titleBar)titleBar.BringToFront();}
    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST=0x84,HTCLIENT=1,HTLEFT=10,HTRIGHT=11,HTTOP=12,HTTOPLEFT=13,HTTOPRIGHT=14,HTBOTTOM=15,HTBOTTOMLEFT=16,HTBOTTOMRIGHT=17;
        base.WndProc(ref m);if(m.Msg!=WM_NCHITTEST||WindowState==FormWindowState.Maximized||m.Result!=(IntPtr)HTCLIENT)return;
        var p=PointToClient(new Point((short)(m.LParam.ToInt64()&0xffff),(short)((m.LParam.ToInt64()>>16)&0xffff)));int grip=Math.Max(5,LogicalToDeviceUnits(6));
        bool l=p.X<grip,r=p.X>=ClientSize.Width-grip,t=p.Y<grip,b=p.Y>=ClientSize.Height-grip;
        if(t&&l)m.Result=(IntPtr)HTTOPLEFT;else if(t&&r)m.Result=(IntPtr)HTTOPRIGHT;else if(b&&l)m.Result=(IntPtr)HTBOTTOMLEFT;else if(b&&r)m.Result=(IntPtr)HTBOTTOMRIGHT;else if(l)m.Result=(IntPtr)HTLEFT;else if(r)m.Result=(IntPtr)HTRIGHT;else if(t)m.Result=(IntPtr)HTTOP;else if(b)m.Result=(IntPtr)HTBOTTOM;
    }
    protected override void OnRightToLeftChanged(EventArgs e){base.OnRightToLeftChanged(e);caption.TextAlign=RightToLeft==RightToLeft.Yes?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft;caption.Padding=RightToLeft==RightToLeft.Yes?new Padding(0,0,12,0):new Padding(12,0,0,0);}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
    [DllImport("user32.dll")]private static extern bool ReleaseCapture();
    [DllImport("user32.dll")]private static extern IntPtr SendMessage(IntPtr hWnd,int msg,IntPtr wParam,IntPtr lParam);
}
