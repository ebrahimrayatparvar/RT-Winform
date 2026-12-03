using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTRatingControl:Control
{
    private int maximum=5;private decimal value;private decimal hover=-1;
    [DefaultValue(5)]public int Maximum{get=>maximum;set{maximum=Math.Clamp(value,1,20);Value=Math.Min(Value,maximum);Invalidate();}}
    [DefaultValue(typeof(decimal),"0")]public decimal Value{get=>value;set{var next=Math.Clamp(value,0,maximum);if(this.value==next)return;this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(true)]public bool AllowHalf{get;set;}=true;
    [DefaultValue(false)]public bool ReadOnly{get;set;}
    [DefaultValue(28)]public int StarSize{get;set;}=28;
    public event EventHandler? ValueChanged;
    public RTRatingControl(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);Size=new Size(160,34);TabStop=true;Cursor=Cursors.Hand;RTThemeManager.Changed+=Changed;}
    private decimal FromX(int x){int size=Math.Max(12,LogicalToDeviceUnits(StarSize));decimal raw=Math.Clamp((decimal)x/size,0,maximum);return AllowHalf?Math.Round(raw*2,MidpointRounding.AwayFromZero)/2:Math.Ceiling(raw);}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!ReadOnly){hover=FromX(e.X);Invalidate();}}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(!ReadOnly&&e.Button==MouseButtons.Left){Focus();Value=FromX(e.X);}}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(ReadOnly)return base.ProcessCmdKey(ref msg,keyData);decimal step=AllowHalf?.5m:1m;if(keyData is Keys.Left or Keys.Down){Value-=step;return true;}if(keyData is Keys.Right or Keys.Up){Value+=step;return true;}if(keyData==Keys.Home){Value=0;return true;}if(keyData==Keys.End){Value=Maximum;return true;}return base.ProcessCmdKey(ref msg,keyData);}
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);int size=Math.Max(12,LogicalToDeviceUnits(StarSize));decimal display=hover>=0?hover:Value;
        for(int i=0;i<Maximum;i++){var r=new Rectangle(i*size,Math.Max(0,(Height-size)/2),size,size);decimal fill=Math.Clamp(display-i,0,1);DrawStar(e.Graphics,r,t.Border,t.Accent,fill);}
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle);
    }
    private static void DrawStar(Graphics g,Rectangle bounds,Color border,Color fill,decimal amount)
    {
        var pts=new PointF[10];double cx=bounds.Left+bounds.Width/2d,cy=bounds.Top+bounds.Height/2d,r=bounds.Width*.45,inner=r*.45;
        for(int i=0;i<10;i++){double a=-Math.PI/2+i*Math.PI/5,rr=i%2==0?r:inner;pts[i]=new((float)(cx+Math.Cos(a)*rr),(float)(cy+Math.Sin(a)*rr));}
        using var path=new System.Drawing.Drawing2D.GraphicsPath();path.AddPolygon(pts);var state=g.Save();g.SetClip(path);using(var empty=new SolidBrush(Color.FromArgb(25,border)))g.FillRectangle(empty,bounds);if(amount>0){using var b=new SolidBrush(fill);g.FillRectangle(b,new RectangleF(bounds.X,bounds.Y,bounds.Width*(float)amount,bounds.Height));}g.Restore(state);using var pen=new Pen(border);g.DrawPath(pen,path);
    }
    private void Changed(object? s,EventArgs e)=>Invalidate();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}