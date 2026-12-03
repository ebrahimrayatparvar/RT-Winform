using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTToggleSwitch:CheckBox
{
    private readonly RTAnimation animation=new();
    private double progress;
    private bool hover;
    [DefaultValue(true)]public bool Animated{get;set;}=true;
    [DefaultValue(140)]public int AnimationDuration{get;set;}=140;
    public RTToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        AutoSize=false;Size=new Size(160,32);ThreeState=true;progress=Checked?1:0;Cursor=Cursors.Hand;RTThemeManager.Changed+=OnThemeChanged;
    }
    private void OnThemeChanged(object? s,EventArgs e)=>Invalidate();
    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);double target=CheckState switch{CheckState.Checked=>1,CheckState.Indeterminate=>.5,_=>0};
        if(!Animated||!IsHandleCreated){progress=target;Invalidate();return;}
        double start=progress;animation.Start(TimeSpan.FromMilliseconds(Math.Max(1,AnimationDuration)),p=>{progress=start+(target-start)*p;Invalidate();});
    }
    protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var palette=RTThemeManager.Profile.Palette;var g=e.Graphics;g.Clear(Parent?.BackColor??t.Surface);if(Width<4||Height<4)return;g.SmoothingMode=SmoothingMode.AntiAlias;
        int h=Math.Min(Height-4,Math.Max(4,LogicalToDeviceUnits(20))),w=Math.Min(Width-2,h*2);if(w<h)return;bool rtl=RightToLeft==RightToLeft.Yes;int x=rtl?Width-w-1:1,y=(Height-h)/2;
        using var track=RTRenderer.Rounded(new Rectangle(x,y,w,h),h/2);Color off=hover?palette.Hover:t.Border;Color on=CheckState==CheckState.Indeterminate?palette.Warning:t.Accent;Color trackColor=Enabled?RTRenderer.Blend(off,on,progress):palette.Disabled;
        using(var fill=new SolidBrush(trackColor))g.FillPath(fill,track);
        int inset=Math.Max(1,LogicalToDeviceUnits(2)),d=h-inset*2;double logical=rtl?1-progress:progress;int thumbX=x+inset+(int)Math.Round((w-h)*logical);
        using(var thumb=new SolidBrush(t.Surface))g.FillEllipse(thumb,thumbX,y+inset,d,d);
        int gap=LogicalToDeviceUnits(8);var label=rtl?new Rectangle(0,0,x-gap,Height):new Rectangle(x+w+gap,0,Width-x-w-gap,Height);
        if(label.Width>0)TextRenderer.DrawText(g,Text,Font,label,Enabled?t.Text:palette.Disabled,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|(rtl?TextFormatFlags.Right|TextFormatFlags.RightToLeft:TextFormatFlags.Left));
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=OnThemeChanged;animation.Dispose();}base.Dispose(disposing);}
}