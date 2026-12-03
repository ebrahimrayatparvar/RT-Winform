using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public sealed record RTKanbanColumn(string Key,string Caption,int WipLimit=0,Color? Accent=null);
public sealed record RTKanbanItem(string Key,string ColumnKey,string Title,string? Description=null,int Progress=0,Color? Accent=null,object? Tag=null);

public sealed class RTKanbanItemEventArgs:EventArgs
{
    public RTKanbanItem Item{get;}
    public RTKanbanItemEventArgs(RTKanbanItem item)=>Item=item;
}
public sealed class RTKanbanItemMovingEventArgs:CancelEventArgs
{
    public RTKanbanItem Item{get;}
    public string TargetColumnKey{get;set;}
    public int TargetIndex{get;set;}
    public RTKanbanItemMovingEventArgs(RTKanbanItem item,string targetColumnKey,int targetIndex){Item=item;TargetColumnKey=targetColumnKey;TargetIndex=targetIndex;}
}

public class RTKanbanBoard:ScrollableControl
{
    private RTKanbanColumn[] columns=Array.Empty<RTKanbanColumn>();
    private readonly List<RTKanbanItem> items=new();
    private readonly Dictionary<string,Rectangle> columnBounds=new(StringComparer.Ordinal);
    private readonly Dictionary<string,Rectangle> itemBounds=new(StringComparer.Ordinal);
    private string? selectedKey,filterText;
    private string? dragKey;
    private Point dragStart;
    private bool dragging;

    [DefaultValue(280)]public int ColumnWidth{get;set;}=280;
    [DefaultValue(100)]public int CardHeight{get;set;}=100;
    [DefaultValue(12)]public int Gap{get;set;}=12;
    [DefaultValue(true)]public bool AllowDrag{get;set;}=true;
    [DefaultValue("")]public string FilterText{get=>filterText??string.Empty;set{filterText=string.IsNullOrWhiteSpace(value)?null:value.Trim();UpdateScroll();Invalidate();}}
    [Browsable(false)]public RTKanbanItem? SelectedItem=>selectedKey is null?null:items.FirstOrDefault(x=>x.Key.Equals(selectedKey,StringComparison.Ordinal));

    public event EventHandler? SelectionChanged;
    public event EventHandler<RTKanbanItemEventArgs>? ItemActivated;
    public event EventHandler<RTKanbanItemMovingEventArgs>? ItemMoving;
    public event EventHandler<RTKanbanItemEventArgs>? ItemMoved;

    public RTKanbanBoard()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        AutoScroll=true;TabStop=true;Size=new Size(900,520);RTThemeManager.Changed+=ThemeChanged;
    }

    public void SetBoard(IEnumerable<RTKanbanColumn> boardColumns,IEnumerable<RTKanbanItem> boardItems)
    {
        columns=boardColumns?.ToArray()??throw new ArgumentNullException(nameof(boardColumns));
        var incoming=boardItems?.ToArray()??throw new ArgumentNullException(nameof(boardItems));
        if(columns.Any(c=>string.IsNullOrWhiteSpace(c.Key)||c.WipLimit<0)||columns.Select(c=>c.Key).Distinct(StringComparer.Ordinal).Count()!=columns.Length)throw new ArgumentException("Column keys must be unique and WIP limits nonnegative.");
        var keys=columns.Select(c=>c.Key).ToHashSet(StringComparer.Ordinal);
        if(incoming.Any(i=>string.IsNullOrWhiteSpace(i.Key)||!keys.Contains(i.ColumnKey)||i.Progress is <0 or >100)||incoming.Select(i=>i.Key).Distinct(StringComparer.Ordinal).Count()!=incoming.Length)throw new ArgumentException("Items require unique keys, valid columns and progress 0-100.");
        foreach(var column in columns.Where(c=>c.WipLimit>0))if(incoming.Count(i=>i.ColumnKey.Equals(column.Key,StringComparison.Ordinal))>column.WipLimit)throw new ArgumentException("Initial items exceed WIP limit for column "+column.Key+".");
        items.Clear();items.AddRange(incoming);selectedKey=null;UpdateScroll();Invalidate();
    }

    public bool UpdateItem(RTKanbanItem replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);int index=items.FindIndex(x=>x.Key.Equals(replacement.Key,StringComparison.Ordinal));if(index<0)return false;
        if(!columns.Any(c=>c.Key.Equals(replacement.ColumnKey,StringComparison.Ordinal))||replacement.Progress is <0 or >100)throw new ArgumentException("Invalid item.",nameof(replacement));
        items[index]=replacement;UpdateScroll();Invalidate();return true;
    }

    public bool MoveItem(string key,string targetColumnKey,int targetIndex=int.MaxValue)
    {
        int sourceIndex=items.FindIndex(x=>x.Key.Equals(key,StringComparison.Ordinal));if(sourceIndex<0)return false;
        var targetColumn=columns.FirstOrDefault(c=>c.Key.Equals(targetColumnKey,StringComparison.Ordinal));if(targetColumn is null)return false;
        var item=items[sourceIndex];var targetItems=items.Where(x=>x.ColumnKey.Equals(targetColumnKey,StringComparison.Ordinal)&&!x.Key.Equals(key,StringComparison.Ordinal)).ToList();
        if(targetColumn.WipLimit>0&&targetItems.Count>=targetColumn.WipLimit&&!item.ColumnKey.Equals(targetColumnKey,StringComparison.Ordinal))return false;
        targetIndex=Math.Clamp(targetIndex,0,targetItems.Count);
        var args=new RTKanbanItemMovingEventArgs(item,targetColumnKey,targetIndex);ItemMoving?.Invoke(this,args);if(args.Cancel)return false;
        targetColumn=columns.FirstOrDefault(c=>c.Key.Equals(args.TargetColumnKey,StringComparison.Ordinal));if(targetColumn is null)return false;
        var allTarget=items.Where(x=>x.ColumnKey.Equals(args.TargetColumnKey,StringComparison.Ordinal)&&!x.Key.Equals(key,StringComparison.Ordinal)).ToList();
        if(targetColumn.WipLimit>0&&allTarget.Count>=targetColumn.WipLimit&&!item.ColumnKey.Equals(targetColumn.Key,StringComparison.Ordinal))return false;
        items.RemoveAt(sourceIndex);item=item with{ColumnKey=targetColumn.Key};
        int insertion=FindInsertionIndex(targetColumn.Key,Math.Clamp(args.TargetIndex,0,allTarget.Count));items.Insert(insertion,item);
        selectedKey=item.Key;UpdateScroll();Invalidate();ItemMoved?.Invoke(this,new(item));return true;
    }

    private int FindInsertionIndex(string columnKey,int indexWithinColumn)
    {
        int seen=0;for(int i=0;i<items.Count;i++){if(!items[i].ColumnKey.Equals(columnKey,StringComparison.Ordinal))continue;if(seen++==indexWithinColumn)return i;}
        int last=items.FindLastIndex(x=>x.ColumnKey.Equals(columnKey,StringComparison.Ordinal));return last<0?items.Count:last+1;
    }

    private IEnumerable<RTKanbanItem> VisibleItems(string columnKey)=>items.Where(i=>i.ColumnKey.Equals(columnKey,StringComparison.Ordinal)&&Matches(i));
    private bool Matches(RTKanbanItem item)=>filterText is null||item.Title.Contains(filterText,StringComparison.CurrentCultureIgnoreCase)||(item.Description?.Contains(filterText,StringComparison.CurrentCultureIgnoreCase)??false);

    private int VisualColumnIndex(int logical)=>RightToLeft==RightToLeft.Yes?columns.Length-1-logical:logical;
    private void UpdateScroll()
    {
        int maxCards=columns.Length==0?0:columns.Max(c=>VisibleItems(c.Key).Count());
        AutoScrollMinSize=new Size(Gap+columns.Length*(Math.Max(160,ColumnWidth)+Gap),Gap+50+maxCards*(Math.Max(64,CardHeight)+Gap)+Gap);
    }

    private void ThemeChanged(object? s,EventArgs e)=>Invalidate();

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(t.Surface);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int cw=Math.Max(160,ColumnWidth),ch=Math.Max(64,CardHeight),gap=Math.Max(4,Gap);columnBounds.Clear();itemBounds.Clear();
        for(int logical=0;logical<columns.Length;logical++)
        {
            var column=columns[logical];int visual=VisualColumnIndex(logical);int x=AutoScrollPosition.X+gap+visual*(cw+gap);var colItems=VisibleItems(column.Key).ToArray();
            int height=Math.Max(ClientSize.Height-gap*2,48+colItems.Length*(ch+gap)+gap);var columnRect=new Rectangle(x,AutoScrollPosition.Y+gap,cw,height);columnBounds[column.Key]=columnRect;
            RTRenderer.Fill(e.Graphics,columnRect,LogicalToDeviceUnits(t.Radius),p.SurfaceAlt,p.SurfaceAlt);using(var pen=new Pen(t.Border))using(var path=RTRenderer.Rounded(columnRect,LogicalToDeviceUnits(t.Radius)))e.Graphics.DrawPath(pen,path);
            Color accent=column.Accent??t.Accent;using(var ab=new SolidBrush(accent))e.Graphics.FillRectangle(ab,new Rectangle(columnRect.Left,columnRect.Top,4,columnRect.Height));
            string header=column.Caption+"  "+colItems.Length+(column.WipLimit>0?"/"+column.WipLimit:string.Empty);
            using(var headerFont=new Font(Font,FontStyle.Bold))TextRenderer.DrawText(e.Graphics,header,headerFont,new Rectangle(x+12,columnRect.Top+7,cw-24,30),t.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
            int y=columnRect.Top+44;
            for(int i=0;i<colItems.Length;i++,y+=ch+gap)PaintCard(e.Graphics,colItems[i],new Rectangle(x+gap,y,cw-gap*2,ch),i);
        }
        if(dragging&&dragKey is not null&&itemBounds.TryGetValue(dragKey,out var source)){using var pen=new Pen(t.Accent,2){DashStyle=System.Drawing.Drawing2D.DashStyle.Dash};e.Graphics.DrawRectangle(pen,source);}
    }

    private void PaintCard(Graphics g,RTKanbanItem item,Rectangle r,int index)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;bool selected=item.Key.Equals(selectedKey,StringComparison.Ordinal);Color fill=selected?RTRenderer.Blend(t.Accent,t.Surface,.86):t.Surface;
        RTRenderer.Fill(g,r,Math.Max(5,LogicalToDeviceUnits(t.Radius)),fill,fill);using(var path=RTRenderer.Rounded(r,Math.Max(5,LogicalToDeviceUnits(t.Radius))))using(var pen=new Pen(selected?t.Accent:t.Border,selected?2:1))g.DrawPath(pen,path);
        if(item.Accent is Color accent){using var b=new SolidBrush(accent);g.FillRectangle(b,r.Left,r.Top,4,r.Height);}
        var title=new Rectangle(r.Left+12,r.Top+10,r.Width-24,24);using(var titleFont=new Font(Font,FontStyle.Bold))TextRenderer.DrawText(g,item.Title,titleFont,title,t.Text,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
        if(!string.IsNullOrWhiteSpace(item.Description)){var desc=new Rectangle(r.Left+12,title.Bottom+3,r.Width-24,Math.Max(20,r.Height-56));TextRenderer.DrawText(g,item.Description,Font,desc,p.MutedText,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));}
        var progress=new Rectangle(r.Left+12,r.Bottom-12,r.Width-24,4);using(var track=new SolidBrush(t.Border))g.FillRectangle(track,progress);if(item.Progress>0){using var fillBrush=new SolidBrush(item.Accent??t.Accent);g.FillRectangle(fillBrush,new Rectangle(progress.Left,progress.Top,(int)Math.Round(progress.Width*item.Progress/100d),progress.Height));}
        itemBounds[item.Key]=r;
    }

    private string? HitItem(Point point)=>itemBounds.FirstOrDefault(x=>x.Value.Contains(point)).Key;
    private string? HitColumn(Point point)=>columnBounds.FirstOrDefault(x=>x.Value.Contains(point)).Key;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);Focus();if(e.Button!=MouseButtons.Left)return;string? key=HitItem(e.Location);if(key is null)return;
        if(selectedKey!=key){selectedKey=key;SelectionChanged?.Invoke(this,EventArgs.Empty);Invalidate();}
        if(AllowDrag){dragKey=key;dragStart=e.Location;dragging=false;}
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);if(!AllowDrag||dragKey is null||(e.Button&MouseButtons.Left)==0)return;
        if(!dragging){var size=SystemInformation.DragSize;var box=new Rectangle(dragStart.X-size.Width/2,dragStart.Y-size.Height/2,size.Width,size.Height);if(!box.Contains(e.Location)){dragging=true;Invalidate();}}
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);if(e.Button!=MouseButtons.Left){dragKey=null;dragging=false;return;}
        string? key=dragKey;bool wasDragging=dragging;dragKey=null;dragging=false;if(!wasDragging||key is null){Invalidate();return;}
        string? column=HitColumn(e.Location);if(column is null){Invalidate();return;}
        var targets=VisibleItems(column).Where(x=>!x.Key.Equals(key,StringComparison.Ordinal)).ToArray();int targetIndex=targets.Length;
        for(int i=0;i<targets.Length;i++)if(itemBounds.TryGetValue(targets[i].Key,out var r)&&e.Y<r.Top+r.Height/2){targetIndex=i;break;}
        MoveItem(key,column,targetIndex);
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);string? key=HitItem(e.Location);var item=key is null?null:items.FirstOrDefault(x=>x.Key==key);if(item is not null)ItemActivated?.Invoke(this,new(item));}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(items.Count==0)return base.ProcessCmdKey(ref msg,keyData);var current=SelectedItem??items.FirstOrDefault(Matches);if(current is null)return base.ProcessCmdKey(ref msg,keyData);
        var columnIndex=Array.FindIndex(columns,c=>c.Key==current.ColumnKey);var inColumn=VisibleItems(current.ColumnKey).ToList();int itemIndex=inColumn.FindIndex(x=>x.Key==current.Key);
        if(keyData==Keys.Up&&itemIndex>0)selectedKey=inColumn[itemIndex-1].Key;
        else if(keyData==Keys.Down&&itemIndex+1<inColumn.Count)selectedKey=inColumn[itemIndex+1].Key;
        else if(keyData is Keys.Left or Keys.Right)
        {
            int delta=keyData==Keys.Right?1:-1;if(RightToLeft==RightToLeft.Yes)delta=-delta;int next=Math.Clamp(columnIndex+delta,0,columns.Length-1);var target=VisibleItems(columns[next].Key).FirstOrDefault();if(target is not null)selectedKey=target.Key;
        }
        else if(keyData is Keys.Enter or Keys.Space){ItemActivated?.Invoke(this,new(current));return true;}else return base.ProcessCmdKey(ref msg,keyData);
        SelectionChanged?.Invoke(this,EventArgs.Empty);Invalidate();return true;
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}
