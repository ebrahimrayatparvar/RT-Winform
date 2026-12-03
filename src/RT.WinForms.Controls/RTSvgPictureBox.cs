using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTSvgPictureBox : Control
{
    private RTVectorIcon? icon;
    private string svg="";
    private float strokeWidth=2;
    [DefaultValue("")]public string Svg {get=>svg;set{value??="";if(svg==value)return;var next=string.IsNullOrWhiteSpace(value)?null:RTVectorIcon.Parse(value);icon?.Dispose();icon=next;svg=value;Invalidate();}}
    [DefaultValue(2f)]public float StrokeWidth{get=>strokeWidth;set{if(!float.IsFinite(value)||value<0)throw new ArgumentOutOfRangeException(nameof(value));strokeWidth=value;Invalidate();}}
    public RTSvgPictureBox(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);BackColor=Color.Transparent;Size=new Size(32,32);RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;var b=Rectangle.Inflate(ClientRectangle,-2,-2);icon?.Draw(e.Graphics,b,Enabled?RTThemeManager.Current.Text:SystemColors.GrayText,strokeWidth);}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;icon?.Dispose();}base.Dispose(disposing);}
}