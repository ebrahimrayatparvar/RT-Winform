using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public sealed record RTTileItem(string Key,string Title,string? Subtitle=null,Image? Image=null,object? Tag=null);

public sealed class RTTileItemEventArgs:EventArgs
{
    public RTTileItem Item{get;}
    public RTTileItemEventArgs(RTTileItem item)=>Item=item;
}

public class RTTileView:ScrollableControl
{
    private RTTileItem[] items=Array.Empty<RTTileItem>();
    private int tileWidth=210,tileHeight=120,gap=12,hover=-1,selected=-1;

    [DefaultValue(210)]public int TileWidth{get=>tileWidth;set{tileWidth=Math.Max(100,value);PerformLayout();Invalidate();}}
    [DefaultValue(120)]public int TileHeight{get=>tileHeight;set{tileHeight=Math.Max(70,value);PerformLayout();Invalidate();}}
    [DefaultValue(12)]public int Gap{get=>gap;set{gap=Math.Max(0,value);PerformLayout();Invalidate();}}
    [DefaultValue(-1)]public int SelectedIndex{get=>selected;set{int next=value<-1||value>=items.Length?-1:value;if(selected==next)return;selected=next;Invalidate();SelectedIndexChanged?.Invoke(this,EventArgs.Empty);}}
    [Browsable(false)]public RTTileItem? SelectedItem=>selected>=0&&selected<items.Length?items[selected]:null;
    public event EventHandler? SelectedIndexChanged;
    public event EventHandler<RTTileItemEventArgs>? ItemActivated;

    public RTTileView()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        AutoScroll=true;TabStop=true;BackColor=RTThemeManager.Current.Surface;RTThemeManager.Changed+=ThemeChanged;
    }

    public void SetItems(IEnumerable<RTTileItem> value){items=value?.ToArray()??throw new ArgumentNullException(nameof(value));if(items.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=items.Length)throw new ArgumentException("Tile keys must be unique.");SelectedIndex=-1;UpdateScroll();Invalidate();}
    public void AddItem(RTTileItem item)=>SetItems(items.Append(item));
    public void RemoveItem(string key)=>SetItems(items.Where(x=>!x.Key.Equals(key,StringComparison.Ordinal)));

    private int Columns=>Math.Max(1,(ClientSize.Width-Gap)/(TileWidth+Gap));
    private Rectangle TileRect(int index)
    {
        int cols=Columns,row=index/cols,col=index%cols;if(RightToLeft==RightToLeft.Yes)col=cols-1-col;return new Rectangle(Gap+col*(TileWidth+Gap)+AutoScrollPosition.X,Gap+row*(TileHeight+Gap)+AutoScrollPosition.Y,TileWidth,TileHeight);
    }
    private int Hit(Point p){for(int i=0;i<items.Length;i++)if(TileRect(i).Contains(p))return i;return -1;}
    private void UpdateScroll(){int rows=(int)Math.Ceiling(items.Length/(double)Columns);AutoScrollMinSize=new Size(0,Gap+rows*(TileHeight+Gap));}
    protected override void OnResize(EventArgs e){base.OnResize(e);UpdateScroll();}
    private void ThemeChanged(object? s,EventArgs e){BackColor=RTThemeManager.Current.Surface;Invalidate();}

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        for(int i=0;i<items.Length;i++)
        {
            var r=TileRect(i);if(!e.ClipRectangle.IntersectsWith(r))continue;
            Color start=i==selected?RTRenderer.Blend(t.Accent,t.Surface,.78):i==hover?p.Hover:t.Surface;
            RTRenderer.Fill(e.Graphics,r,LogicalToDeviceUnits(t.Radius),start,start);
            using(var path=RTRenderer.Rounded(r,LogicalToDeviceUnits(t.Radius)))using(var pen=new Pen(i==selected?t.Accent:t.Border,i==selected?2:1))e.Graphics.DrawPath(pen,path);
            int imageSpace=items[i].Image is null?0:Math.Min(64,r.Height-24);
            if(items[i].Image is Image image)e.Graphics.DrawImage(image,new Rectangle(r.Left+12,r.Top+12,imageSpace,imageSpace));
            int left=r.Left+14+(imageSpace>0?imageSpace+10:0);var title=new Rectangle(left,r.Top+16,Math.Max(10,r.Right-left-14),28);
            TextRenderer.DrawText(e.Graphics,items[i].Title,Font,title,t.Text,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
            if(!string.IsNullOrEmpty(items[i].Subtitle)){var sub=new Rectangle(left,title.Bottom+3,Math.Max(10,r.Right-left-14),Math.Max(18,r.Bottom-title.Bottom-12));TextRenderer.DrawText(e.Graphics,items[i].Subtitle,Font,sub,p.MutedText,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));}
        }
        if(Focused&&SelectedIndex>=0)ControlPaint.DrawFocusRectangle(e.Graphics,TileRect(SelectedIndex));
    }

    protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);int h=Hit(e.Location);if(hover!=h){hover=h;Invalidate();}}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=-1;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();SelectedIndex=Hit(e.Location);}}
    protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);int i=Hit(e.Location);if(i>=0)ItemActivated?.Invoke(this,new RTTileItemEventArgs(items[i]));}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(items.Length==0)return base.ProcessCmdKey(ref msg,keyData);int cols=Columns,next=SelectedIndex<0?0:SelectedIndex;
        if(keyData==Keys.Left)next--;else if(keyData==Keys.Right)next++;else if(keyData==Keys.Up)next-=cols;else if(keyData==Keys.Down)next+=cols;else if(keyData is Keys.Enter or Keys.Space){if(SelectedItem is RTTileItem item)ItemActivated?.Invoke(this,new(item));return true;}else return base.ProcessCmdKey(ref msg,keyData);
        SelectedIndex=Math.Clamp(next,0,items.Length-1);EnsureSelectedVisible();return true;
    }

    private void EnsureSelectedVisible()
    {
        if(SelectedIndex<0)return;var r=TileRect(SelectedIndex);int y=-AutoScrollPosition.Y;
        if(r.Top<0)AutoScrollPosition=new Point(0,Math.Max(0,y+r.Top-Gap));
        else if(r.Bottom>ClientSize.Height)AutoScrollPosition=new Point(0,Math.Max(0,y+r.Bottom-ClientSize.Height+Gap));
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}
