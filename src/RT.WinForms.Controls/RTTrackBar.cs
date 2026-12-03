using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTTrackBar:Control
{
    private int minimum,maximum=100,value;
    private bool dragging,hover;
    [DefaultValue(0)]public int Minimum{get=>minimum;set{if(value>=maximum)throw new ArgumentOutOfRangeException(nameof(value));minimum=value;Value=Math.Clamp(Value,minimum,maximum);Invalidate();}}
    [DefaultValue(100)]public int Maximum{get=>maximum;set{if(value<=minimum)throw new ArgumentOutOfRangeException(nameof(value));maximum=value;Value=Math.Clamp(Value,minimum,maximum);Invalidate();}}
    [DefaultValue(0)]public int Value{get=>value;set{int next=Math.Clamp(value,minimum,maximum);if(this.value==next)return;this.value=next;Invalidate();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(1)]public int SmallChange{get;set;}=1;
    [DefaultValue(10)]public int LargeChange{get;set;}=10;
    [DefaultValue(Orientation.Horizontal)]public Orientation Orientation{get;set;}
    [DefaultValue(true)]public bool ShowValue{get;set;}=true;
    public event EventHandler? ValueChanged;
    public RTTrackBar(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);Size=new Size(220,36);TabStop=true;Cursor=Cursors.Hand;RTThemeManager.Changed+=Changed;}
    private void Changed(object? s,EventArgs e)=>Invalidate();
    private double Ratio=>(double)(Value-Minimum)/(Maximum-Minimum);
    protected override void OnPaint(PaintEventArgs e)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(Parent?.BackColor??t.Surface);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        int pad=LogicalToDeviceUnits(12),thickness=Math.Max(4,LogicalToDeviceUnits(5)),thumb=Math.Max(14,LogicalToDeviceUnits(16));Rectangle track;Point center;
        if(Orientation==Orientation.Horizontal){int y=Height/2;track=new Rectangle(pad,y-thickness/2,Math.Max(1,Width-pad*2),thickness);int x=track.Left+(int)Math.Round(track.Width*Ratio);center=new Point(x,y);}
        else{int x=Width/2;track=new Rectangle(x-thickness/2,pad,thickness,Math.Max(1,Height-pad*2));int y=track.Bottom-(int)Math.Round(track.Height*Ratio);center=new Point(x,y);}
        RTRenderer.Fill(e.Graphics,track,thickness/2,p.Border,p.Border);Rectangle fill=track;if(Orientation==Orientation.Horizontal)fill.Width=Math.Max(1,center.X-track.Left);else{fill.Y=center.Y;fill.Height=Math.Max(1,track.Bottom-center.Y);}RTRenderer.Fill(e.Graphics,fill,thickness/2,t.Accent,t.Accent);
        using var shadow=new SolidBrush(Color.FromArgb(35,0,0,0));e.Graphics.FillEllipse(shadow,center.X-thumb/2+1,center.Y-thumb/2+2,thumb,thumb);using var b=new SolidBrush(hover||Focused?p.Hover:t.Surface);using var pen=new Pen(t.Accent,2);e.Graphics.FillEllipse(b,center.X-thumb/2,center.Y-thumb/2,thumb,thumb);e.Graphics.DrawEllipse(pen,center.X-thumb/2,center.Y-thumb/2,thumb,thumb);
        if(ShowValue){var text=Value.ToString();var r=Orientation==Orientation.Horizontal?new Rectangle(center.X-30,0,60,Math.Max(1,center.Y-thumb/2-2)):new Rectangle(0,center.Y-10,Math.Max(1,center.X-thumb/2-4),20);TextRenderer.DrawText(e.Graphics,text,Font,r,t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle);
    }
    private void UpdateFrom(Point p)
    {
        int pad=LogicalToDeviceUnits(12);double ratio=Orientation==Orientation.Horizontal?(double)(p.X-pad)/Math.Max(1,Width-pad*2):1-(double)(p.Y-pad)/Math.Max(1,Height-pad*2);Value=Minimum+(int)Math.Round(Math.Clamp(ratio,0,1)*(Maximum-Minimum));
    }
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){dragging=true;Capture=true;Focus();UpdateFrom(e.Location);}}
    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);hover=true;if(dragging)UpdateFrom(e.Location);Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData is Keys.Left or Keys.Down){Value-=SmallChange;return true;}if(keyData is Keys.Right or Keys.Up){Value+=SmallChange;return true;}if(keyData==Keys.PageDown){Value-=LargeChange;return true;}if(keyData==Keys.PageUp){Value+=LargeChange;return true;}if(keyData==Keys.Home){Value=Minimum;return true;}if(keyData==Keys.End){Value=Maximum;return true;}return base.ProcessCmdKey(ref msg,keyData);}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}