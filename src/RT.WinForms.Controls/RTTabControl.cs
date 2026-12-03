using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public sealed class RTTabClosingEventArgs:CancelEventArgs
{
    public TabPage Page{get;}
    public int Index{get;}
    public RTTabClosingEventArgs(TabPage page,int index){Page=page;Index=index;}
}

public class RTTabControl:TabControl
{
    private int dragIndex=-1;
    private Point dragStart;

    [DefaultValue(false)]public bool ShowCloseButtons{get;set;}
    [DefaultValue(false)]public bool AllowTabReorder{get;set;}
    [DefaultValue(130)]public int TabWidth{get=>ItemSize.Width;set{if(value<48)throw new ArgumentOutOfRangeException(nameof(value));ItemSize=new Size(value,ItemSize.Height);Invalidate();}}
    [DefaultValue(38)]public int TabHeight{get=>ItemSize.Height;set{if(value<24)throw new ArgumentOutOfRangeException(nameof(value));ItemSize=new Size(ItemSize.Width,value);Invalidate();}}
    public event EventHandler<RTTabClosingEventArgs>? TabClosing;
    public event EventHandler? TabsReordered;

    public RTTabControl()
    {
        DrawMode=TabDrawMode.OwnerDrawFixed;SizeMode=TabSizeMode.Fixed;ItemSize=new Size(130,38);Padding=new Point(16,6);
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
        AllowDrop=true;RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }

    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;foreach(TabPage p in TabPages){p.BackColor=t.Surface;p.ForeColor=t.Text;}Invalidate();}
    protected override void OnControlAdded(ControlEventArgs e){base.OnControlAdded(e);if(e.Control is TabPage p){p.BackColor=RTThemeManager.Current.Surface;p.ForeColor=RTThemeManager.Current.Text;}}

    private Rectangle CloseRect(int index)
    {
        var rect=GetTabRect(index);int size=Math.Min(16,Math.Max(12,rect.Height-14));
        bool rtl=RightToLeft==RightToLeft.Yes;
        return new Rectangle(rtl?rect.Left+7:rect.Right-size-7,rect.Top+(rect.Height-size)/2,size,size);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=TabPages.Count)return;var t=RTThemeManager.Current;var palette=RTThemeManager.Profile.Palette;var rect=GetTabRect(e.Index);bool selected=SelectedIndex==e.Index;
        using var bg=new SolidBrush(selected?palette.Hover:t.Surface);e.Graphics.FillRectangle(bg,rect);
        if(selected){using var accent=new SolidBrush(t.Accent);e.Graphics.FillRectangle(accent,new Rectangle(rect.Left+8,rect.Bottom-3,Math.Max(1,rect.Width-16),3));}
        var textRect=rect;
        if(ShowCloseButtons)
        {
            var close=CloseRect(e.Index);int reserve=close.Width+14;
            textRect=RightToLeft==RightToLeft.Yes?new Rectangle(rect.Left+reserve,rect.Top,Math.Max(1,rect.Width-reserve),rect.Height):new Rectangle(rect.Left,rect.Top,Math.Max(1,rect.Width-reserve),rect.Height);
            using var pen=new Pen(selected?t.Accent:palette.MutedText,Math.Max(1,LogicalToDeviceUnits(1))){StartCap=System.Drawing.Drawing2D.LineCap.Round,EndCap=System.Drawing.Drawing2D.LineCap.Round};
            e.Graphics.DrawLine(pen,close.Left+3,close.Top+3,close.Right-3,close.Bottom-3);e.Graphics.DrawLine(pen,close.Right-3,close.Top+3,close.Left+3,close.Bottom-3);
        }
        var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;if(RightToLeft==RightToLeft.Yes)flags|=TextFormatFlags.RightToLeft;
        TextRenderer.DrawText(e.Graphics,TabPages[e.Index].Text,Font,textRect,selected?t.Accent:t.Text,flags);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        int index=HitTest(e.Location);
        if(index<0)return;
        if(ShowCloseButtons&&CloseRect(index).Contains(e.Location))
        {
            var args=new RTTabClosingEventArgs(TabPages[index],index);TabClosing?.Invoke(this,args);
            if(!args.Cancel){var page=TabPages[index];TabPages.Remove(page);page.Dispose();}
            return;
        }
        if(AllowTabReorder&&e.Button==MouseButtons.Left){dragIndex=index;dragStart=e.Location;}
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if(!AllowTabReorder||dragIndex<0||(e.Button&MouseButtons.Left)==0)return;
        var dragSize=SystemInformation.DragSize;var dragRect=new Rectangle(dragStart.X-dragSize.Width/2,dragStart.Y-dragSize.Height/2,dragSize.Width,dragSize.Height);
        if(!dragRect.Contains(e.Location)){DoDragDrop(TabPages[dragIndex],DragDropEffects.Move);dragIndex=-1;}
    }
    protected override void OnMouseUp(MouseEventArgs e){dragIndex=-1;base.OnMouseUp(e);}
    protected override void OnDragOver(DragEventArgs drgevent){base.OnDragOver(drgevent);drgevent.Effect=AllowTabReorder&&drgevent.Data?.GetDataPresent(typeof(TabPage))==true?DragDropEffects.Move:DragDropEffects.None;}
    protected override void OnDragDrop(DragEventArgs drgevent)
    {
        base.OnDragDrop(drgevent);if(!AllowTabReorder||drgevent.Data?.GetData(typeof(TabPage)) is not TabPage page)return;
        var point=PointToClient(new Point(drgevent.X,drgevent.Y));int target=HitTest(point);int source=TabPages.IndexOf(page);
        if(target<0)target=TabPages.Count-1;if(source<0||target<0||source==target)return;
        TabPages.Remove(page);TabPages.Insert(Math.Min(target,TabPages.Count),page);SelectedTab=page;TabsReordered?.Invoke(this,EventArgs.Empty);
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(ShowCloseButtons&&keyData==(Keys.Control|Keys.W)&&SelectedIndex>=0)
        {
            int index=SelectedIndex;var args=new RTTabClosingEventArgs(TabPages[index],index);TabClosing?.Invoke(this,args);
            if(!args.Cancel){var page=TabPages[index];TabPages.Remove(page);page.Dispose();}
            return true;
        }
        return base.ProcessCmdKey(ref msg,keyData);
    }

    private int HitTest(Point point){for(int i=0;i<TabPages.Count;i++)if(GetTabRect(i).Contains(point))return i;return -1;}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}