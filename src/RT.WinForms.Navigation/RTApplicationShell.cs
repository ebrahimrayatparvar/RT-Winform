using RT.WinForms.Core;
using RT.WinForms.Controls;
namespace RT.WinForms.Navigation;
public class RTForm:Form
{
    public RTForm(){AutoScaleMode=AutoScaleMode.Dpi;RTThemeManager.Changed+=Changed;ApplyTheme();}
    private void Changed(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}
public class RTNavigationBar:RTButtonGroup{}
public class RTMenuStrip:MenuStrip
{
    public RTMenuStrip(){Renderer=new RTToolStripRenderer();RTThemeManager.Changed+=Changed;Changed(null,EventArgs.Empty);}
    private void Changed(object? s,EventArgs e){BackColor=RTThemeManager.Current.Surface;ForeColor=RTThemeManager.Current.Text;Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}
public class RTContextMenu:ContextMenuStrip
{
    public RTContextMenu(){Renderer=new RTToolStripRenderer();RTThemeManager.Changed+=Changed;Changed(null,EventArgs.Empty);}
    private void Changed(object? s,EventArgs e){BackColor=RTThemeManager.Current.Surface;ForeColor=RTThemeManager.Current.Text;Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}
public class RTToolBar:ToolStrip
{
    public RTToolBar(){Renderer=new RTToolStripRenderer();GripStyle=ToolStripGripStyle.Hidden;RTThemeManager.Changed+=Changed;Changed(null,EventArgs.Empty);}
    private void Changed(object? s,EventArgs e){BackColor=RTThemeManager.Current.Surface;ForeColor=RTThemeManager.Current.Text;Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}
public class RTStatusBar:StatusStrip
{
    public RTStatusBar(){Renderer=new RTToolStripRenderer();RTThemeManager.Changed+=Changed;Changed(null,EventArgs.Empty);}
    private void Changed(object? s,EventArgs e){BackColor=RTThemeManager.Current.Surface;ForeColor=RTThemeManager.Current.Text;Invalidate();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}
internal class RTToolStripRenderer:ToolStripProfessionalRenderer
{
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(RTThemeManager.Current.Surface);}
    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){var t=RTThemeManager.Current;using var b=new SolidBrush(e.Item.Selected?RTRenderer.Blend(t.Surface,t.Accent,.18):t.Surface);e.Graphics.FillRectangle(b,new Rectangle(Point.Empty,e.Item.Size));}
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){e.TextColor=e.Item.Enabled?RTThemeManager.Current.Text:SystemColors.GrayText;base.OnRenderItemText(e);}
}
public class RTSplashScreen:RTForm
{
    public RTSplashScreen(){FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.CenterScreen;ShowInTaskbar=false;ClientSize=new Size(480,260);Controls.Add(new RTLabel{Text="RT WinForms",Dock=DockStyle.Top,Font=new Font("Segoe UI",22,FontStyle.Bold)});Controls.Add(new RTLoadingIndicator{Dock=DockStyle.Bottom,Running=true,Height=60});}
}
public static class RTToast
{
    public static void Show(Form owner,string message,int durationMilliseconds=3000)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if(durationMilliseconds<100)throw new ArgumentOutOfRangeException(nameof(durationMilliseconds));
        var popup=new RTForm{FormBorderStyle=FormBorderStyle.FixedToolWindow,ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Size=new Size(340,100),Text="Notification"};
        popup.Controls.Add(new Label{Text=message,Dock=DockStyle.Fill,Padding=new Padding(12)});
        var area=Screen.FromControl(owner).WorkingArea;popup.Location=new Point(area.Right-popup.Width-12,area.Bottom-popup.Height-12);
        var timer=new System.Windows.Forms.Timer{Interval=durationMilliseconds};timer.Tick+=(_,_)=>popup.Close();popup.FormClosed+=(_,_)=>timer.Dispose();popup.Show(owner);timer.Start();
    }
}
public class RTNotification:RTCardPanel
{
    public RTNotification(){Height=72;}
}