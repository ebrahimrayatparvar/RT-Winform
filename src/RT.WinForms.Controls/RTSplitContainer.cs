using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTSplitContainer:SplitContainer
{
    private Color splitterColor=Color.Empty;
    [DefaultValue(typeof(Color),"Empty")]public Color SplitterColor{get=>splitterColor;set{splitterColor=value;Invalidate();}}
    [DefaultValue(true)]public bool ShowGrip{get;set;}=true;
    public RTSplitContainer(){SplitterWidth=6;Panel1MinSize=20;Panel2MinSize=20;Paint+=PaintSplitter;ApplyTheme();RTThemeManager.Changed+=ThemeChanged;}
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Panel1.BackColor=t.Surface;Panel2.BackColor=t.Surface;Invalidate();}
    private void PaintSplitter(object? s,PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var rect=SplitterRectangle;using var b=new SolidBrush(splitterColor.IsEmpty?t.Border:splitterColor);e.Graphics.FillRectangle(b,rect);if(!ShowGrip)return;
        using var grip=new SolidBrush(RTThemeManager.Profile.Palette.MutedText);if(Orientation==Orientation.Vertical){int x=rect.Left+rect.Width/2;for(int y=rect.Top+rect.Height/2-8;y<=rect.Top+rect.Height/2+8;y+=4)e.Graphics.FillEllipse(grip,x-1,y-1,3,3);}else{int y=rect.Top+rect.Height/2;for(int x=rect.Left+rect.Width/2-8;x<=rect.Left+rect.Width/2+8;x+=4)e.Graphics.FillEllipse(grip,x-1,y-1,3,3);}
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}