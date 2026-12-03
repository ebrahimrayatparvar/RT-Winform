using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public enum RTTimelineOrientation{Vertical,Horizontal}
public sealed record RTTimelineItem(string Key,DateTime Time,string Title,string? Description=null,Color? Accent=null,object? Tag=null);

public sealed class RTTimelineItemEventArgs:EventArgs
{
    public RTTimelineItem Item{get;}
    public RTTimelineItemEventArgs(RTTimelineItem item)=>Item=item;
}

public class RTTimelineControl:ScrollableControl
{
    private RTTimelineItem[] items=Array.Empty<RTTimelineItem>();
    private readonly Dictionary<string,Rectangle> hitBounds=new(StringComparer.Ordinal);
    private string? selectedKey,filterText;
    private RTTimelineOrientation orientation=RTTimelineOrientation.Vertical;
    private bool newestFirst=true;

    [DefaultValue(RTTimelineOrientation.Vertical)]public RTTimelineOrientation Orientation{get=>orientation;set{if(orientation==value)return;orientation=value;UpdateScroll();Invalidate();}}
    [DefaultValue(true)]public bool NewestFirst{get=>newestFirst;set{if(newestFirst==value)return;newestFirst=value;Sort();UpdateScroll();Invalidate();}}
    [DefaultValue(86)]public int ItemHeight{get;set;}=86;
    [DefaultValue(210)]public int ItemWidth{get;set;}=210;
    [DefaultValue(18)]public int Gap{get;set;}=18;
    [DefaultValue("")]public string FilterText{get=>filterText??string.Empty;set{filterText=string.IsNullOrWhiteSpace(value)?null:value.Trim();UpdateScroll();Invalidate();}}
    [Browsable(false)]public RTTimelineItem? SelectedItem=>selectedKey is null?null:items.FirstOrDefault(x=>x.Key.Equals(selectedKey,StringComparison.Ordinal));

    public event EventHandler? SelectionChanged;
    public event EventHandler<RTTimelineItemEventArgs>? ItemActivated;

    public RTTimelineControl()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        AutoScroll=true;TabStop=true;Size=new Size(720,420);RTThemeManager.Changed+=Changed;RTCalendar.Changed+=Changed;
    }

    public void SetItems(IEnumerable<RTTimelineItem> value)
    {
        items=value?.ToArray()??throw new ArgumentNullException(nameof(value));
        if(items.Any(x=>string.IsNullOrWhiteSpace(x.Key))||items.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=items.Length)throw new ArgumentException("Timeline item keys must be nonempty and unique.");
        Sort();selectedKey=null;UpdateScroll();Invalidate();
    }

    public void AddItem(RTTimelineItem item)
    {
        if(items.Any(x=>x.Key.Equals(item.Key,StringComparison.Ordinal)))throw new ArgumentException("Duplicate timeline key.",nameof(item));
        items=items.Append(item).ToArray();Sort();UpdateScroll();Invalidate();
    }

    public bool RemoveItem(string key)
    {
        int index=Array.FindIndex(items,x=>x.Key.Equals(key,StringComparison.Ordinal));if(index<0)return false;items=items.Where((_,i)=>i!=index).ToArray();
        if(selectedKey==key){selectedKey=null;SelectionChanged?.Invoke(this,EventArgs.Empty);}UpdateScroll();Invalidate();return true;
    }

    private void Sort()=>Array.Sort(items,(a,b)=>newestFirst?b.Time.CompareTo(a.Time):a.Time.CompareTo(b.Time));
    private RTTimelineItem[] VisibleItems()=>items.Where(x=>filterText is null||x.Title.Contains(filterText,StringComparison.CurrentCultureIgnoreCase)||(x.Description?.Contains(filterText,StringComparison.CurrentCultureIgnoreCase)??false)).ToArray();
    private void Changed(object? s,EventArgs e)=>Invalidate();

    private void UpdateScroll()
    {
        var visible=VisibleItems();int gap=Math.Max(4,Gap);
        AutoScrollMinSize=orientation==RTTimelineOrientation.Vertical
            ?new Size(0,gap+visible.Length*(Math.Max(58,ItemHeight)+gap))
            :new Size(gap+visible.Length*(Math.Max(140,ItemWidth)+gap),0);
    }

    protected override void OnResize(EventArgs e){base.OnResize(e);UpdateScroll();}

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(t.Surface);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;hitBounds.Clear();
        var visible=VisibleItems();if(visible.Length==0){TextRenderer.DrawText(e.Graphics,RTLocalization.Text("Common.NoData","No data"),Font,ClientRectangle,p.MutedText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        if(orientation==RTTimelineOrientation.Vertical)PaintVertical(e.Graphics,visible);else PaintHorizontal(e.Graphics,visible);
    }

    private void PaintVertical(Graphics g,RTTimelineItem[] visible)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;int gap=Math.Max(4,Gap),h=Math.Max(58,ItemHeight),lineX=RightToLeft==RightToLeft.Yes?Width-42:42;
        using var line=new Pen(t.Border,2);g.DrawLine(line,lineX,AutoScrollPosition.Y+gap,lineX,AutoScrollPosition.Y+gap+visible.Length*(h+gap)-gap);
        for(int i=0;i<visible.Length;i++)
        {
            var item=visible[i];int y=AutoScrollPosition.Y+gap+i*(h+gap);Color accent=item.Accent??t.Accent;
            using(var dot=new SolidBrush(accent))g.FillEllipse(dot,lineX-6,y+18,12,12);
            int left=RightToLeft==RightToLeft.Yes?gap:lineX+20;int right=RightToLeft==RightToLeft.Yes?lineX-20:Width-gap;var card=new Rectangle(left,y,Math.Max(80,right-left),h);PaintCard(g,item,card,accent,p);
        }
    }

    private void PaintHorizontal(Graphics g,RTTimelineItem[] visible)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;int gap=Math.Max(4,Gap),w=Math.Max(140,ItemWidth),lineY=Math.Max(60,Height/2);
        using var line=new Pen(t.Border,2);g.DrawLine(line,AutoScrollPosition.X+gap,lineY,AutoScrollPosition.X+gap+visible.Length*(w+gap)-gap,lineY);
        for(int i=0;i<visible.Length;i++)
        {
            int logical=RightToLeft==RightToLeft.Yes?visible.Length-1-i:i;var item=visible[i];int x=AutoScrollPosition.X+gap+logical*(w+gap);Color accent=item.Accent??t.Accent;
            using(var dot=new SolidBrush(accent))g.FillEllipse(dot,x+w/2-6,lineY-6,12,12);
            bool top=i%2==0;int h=Math.Max(76,Math.Min(130,Height/2-24));var card=new Rectangle(x,top?lineY-h-16:lineY+16,w,h);PaintCard(g,item,card,accent,p);
        }
    }

    private void PaintCard(Graphics g,RTTimelineItem item,Rectangle card,Color accent,RTThemePalette p)
    {
        var t=RTThemeManager.Current;bool selected=item.Key.Equals(selectedKey,StringComparison.Ordinal);Color fill=selected?RTRenderer.Blend(accent,t.Surface,.88):t.Surface;
        RTRenderer.Fill(g,card,Math.Max(5,LogicalToDeviceUnits(t.Radius)),fill,fill);using(var path=RTRenderer.Rounded(card,Math.Max(5,LogicalToDeviceUnits(t.Radius))))using(var pen=new Pen(selected?accent:t.Border,selected?2:1))g.DrawPath(pen,path);
        var dateRect=new Rectangle(card.Left+10,card.Top+7,card.Width-20,20);TextRenderer.DrawText(g,RTCalendar.Format(item.Time)+"  "+item.Time.ToString("HH:mm"),Font,dateRect,accent,TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
        using var titleFont=new Font(Font,FontStyle.Bold);var titleRect=new Rectangle(card.Left+10,dateRect.Bottom+2,card.Width-20,22);TextRenderer.DrawText(g,item.Title,titleFont,titleRect,t.Text,TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
        if(!string.IsNullOrWhiteSpace(item.Description)){var desc=new Rectangle(card.Left+10,titleRect.Bottom+2,card.Width-20,Math.Max(18,card.Bottom-titleRect.Bottom-9));TextRenderer.DrawText(g,item.Description,Font,desc,p.MutedText,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));}
        hitBounds[item.Key]=card;
    }

    private string? Hit(Point point)=>hitBounds.FirstOrDefault(x=>x.Value.Contains(point)).Key;
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);Focus();if(e.Button!=MouseButtons.Left)return;var key=Hit(e.Location);if(key!=selectedKey){selectedKey=key;SelectionChanged?.Invoke(this,EventArgs.Empty);Invalidate();}}
    protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);var key=Hit(e.Location);var item=key is null?null:items.FirstOrDefault(x=>x.Key==key);if(item is not null)ItemActivated?.Invoke(this,new(item));}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        var visible=VisibleItems();if(visible.Length==0)return base.ProcessCmdKey(ref msg,keyData);int index=selectedKey is null?-1:Array.FindIndex(visible,x=>x.Key==selectedKey);
        int delta=keyData is Keys.Up or Keys.Left?-1:keyData is Keys.Down or Keys.Right?1:0;if(delta!=0){index=Math.Clamp(index<0?0:index+delta,0,visible.Length-1);selectedKey=visible[index].Key;SelectionChanged?.Invoke(this,EventArgs.Empty);Invalidate();return true;}
        if(keyData is Keys.Enter or Keys.Space&&SelectedItem is RTTimelineItem item){ItemActivated?.Invoke(this,new(item));return true;}return base.ProcessCmdKey(ref msg,keyData);
    }

    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;RTCalendar.Changed-=Changed;}base.Dispose(disposing);}
}
