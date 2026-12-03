using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Scheduler;

public enum RTGanttScale{Day,Week,Month}
public sealed record RTGanttTask(string Key,string Title,DateTime Start,DateTime End,int Progress=0,string? ParentKey=null,Color? Accent=null,object? Tag=null);
public sealed record RTGanttDependency(string PredecessorKey,string SuccessorKey);

public sealed class RTGanttTaskChangingEventArgs:CancelEventArgs
{
    public RTGanttTask Original{get;}
    public RTGanttTask Proposed{get;set;}
    public RTGanttTaskChangingEventArgs(RTGanttTask original,RTGanttTask proposed){Original=original;Proposed=proposed;}
}

public sealed class RTGanttTaskEventArgs:EventArgs
{
    public RTGanttTask Task{get;}
    public RTGanttTaskEventArgs(RTGanttTask task)=>Task=task;
}

public class RTGanttControl:ScrollableControl
{
    private sealed record VisibleTask(RTGanttTask Task,int Level);
    private RTGanttTask[] tasks=Array.Empty<RTGanttTask>();
    private RTGanttDependency[] dependencies=Array.Empty<RTGanttDependency>();
    private readonly Dictionary<string,List<RTGanttTask>> children=new(StringComparer.Ordinal);
    private readonly HashSet<string> collapsed=new(StringComparer.Ordinal);
    private readonly List<VisibleTask> visible=new();
    private readonly Dictionary<string,Rectangle> barBounds=new(StringComparer.Ordinal);
    private readonly Dictionary<string,Rectangle> rowBounds=new(StringComparer.Ordinal);
    private int selected=-1;
    private RTGanttScale scale=RTGanttScale.Day;
    private int rowHeight=34,treeWidth=280,dayWidth=34;

    [DefaultValue(RTGanttScale.Day)]public RTGanttScale Scale{get=>scale;set{if(scale==value)return;scale=value;UpdateScroll();Invalidate();}}
    [DefaultValue(34)]public int RowHeight{get=>rowHeight;set{rowHeight=Math.Max(24,value);UpdateScroll();Invalidate();}}
    [DefaultValue(280)]public int TreeWidth{get=>treeWidth;set{treeWidth=Math.Max(140,value);UpdateScroll();Invalidate();}}
    [DefaultValue(34)]public int DayWidth{get=>dayWidth;set{dayWidth=Math.Clamp(value,12,120);UpdateScroll();Invalidate();}}
    [Browsable(false)]public RTGanttTask? SelectedTask=>selected>=0&&selected<visible.Count?visible[selected].Task:null;
    [Browsable(false)]public IReadOnlyList<RTGanttTask> Tasks=>tasks;
    [Browsable(false)]public IReadOnlyList<RTGanttDependency> Dependencies=>dependencies;
    [Browsable(false)]public DateTime RangeStart=>tasks.Length==0?DateTime.Today:tasks.Min(x=>x.Start).Date;
    [Browsable(false)]public DateTime RangeEnd=>tasks.Length==0?DateTime.Today.AddDays(1):tasks.Max(x=>x.End).Date.AddDays(1);

    public event EventHandler? SelectedTaskChanged;
    public event EventHandler<RTGanttTaskEventArgs>? TaskActivated;
    public event EventHandler? StructureChanged;
    public event EventHandler<RTGanttTaskChangingEventArgs>? TaskChanging;
    public event EventHandler<RTGanttTaskEventArgs>? TaskChanged;

    public RTGanttControl()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        AutoScroll=true;TabStop=true;Size=new Size(850,460);RTThemeManager.Changed+=Changed;RTCalendar.Changed+=Changed;
    }

    public void SetTasks(IEnumerable<RTGanttTask> value,IEnumerable<RTGanttDependency>? links=null)
    {
        tasks=value?.ToArray()??throw new ArgumentNullException(nameof(value));dependencies=links?.ToArray()??Array.Empty<RTGanttDependency>();
        if(tasks.Any(t=>string.IsNullOrWhiteSpace(t.Key)||t.End<=t.Start||t.Progress is <0 or >100)||tasks.Select(t=>t.Key).Distinct(StringComparer.Ordinal).Count()!=tasks.Length)throw new ArgumentException("Tasks require unique keys, valid dates and progress 0-100.");
        var index=tasks.ToDictionary(x=>x.Key,StringComparer.Ordinal);
        if(tasks.Any(t=>t.ParentKey is not null&&!index.ContainsKey(t.ParentKey)))throw new ArgumentException("Unknown parent task.");
        if(dependencies.Any(d=>!index.ContainsKey(d.PredecessorKey)||!index.ContainsKey(d.SuccessorKey)||d.PredecessorKey==d.SuccessorKey))throw new ArgumentException("Invalid dependency.");
        ValidateHierarchy(index);ValidateDependencies(index);
        children.Clear();foreach(var group in tasks.Where(x=>x.ParentKey is not null).GroupBy(x=>x.ParentKey!,StringComparer.Ordinal))children[group.Key]=group.OrderBy(x=>x.Start).ThenBy(x=>x.Title,StringComparer.CurrentCulture).ToList();
        collapsed.Clear();selected=-1;Rebuild();StructureChanged?.Invoke(this,EventArgs.Empty);
    }

    private void ValidateDependencies(Dictionary<string,RTGanttTask> index)
    {
        var outgoing=dependencies.GroupBy(x=>x.PredecessorKey,StringComparer.Ordinal).ToDictionary(g=>g.Key,g=>g.Select(x=>x.SuccessorKey).ToArray(),StringComparer.Ordinal);
        var state=new Dictionary<string,int>(StringComparer.Ordinal);
        bool Visit(string key)
        {
            if(state.TryGetValue(key,out int s))return s==2;
            state[key]=1;
            if(outgoing.TryGetValue(key,out var next))foreach(var child in next){if(state.TryGetValue(child,out int cs)&&cs==1)throw new ArgumentException("Task dependencies contain a cycle.");if(!Visit(child))return false;}
            state[key]=2;return true;
        }
        foreach(var key in index.Keys)Visit(key);
    }

    private void ValidateHierarchy(Dictionary<string,RTGanttTask> index)
    {
        foreach(var task in tasks)
        {
            var seen=new HashSet<string>(StringComparer.Ordinal);var current=task;
            while(current.ParentKey is string parent)
            {
                if(!seen.Add(parent))throw new ArgumentException("Task hierarchy contains a cycle.");
                current=index[parent];
            }
        }
    }

    public bool UpdateTask(RTGanttTask replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);if(replacement.End<=replacement.Start||replacement.Progress is <0 or >100)throw new ArgumentException("Task range or progress is invalid.",nameof(replacement));
        int index=Array.FindIndex(tasks,x=>x.Key.Equals(replacement.Key,StringComparison.Ordinal));if(index<0)return false;var original=tasks[index];
        if(!string.Equals(original.ParentKey,replacement.ParentKey,StringComparison.Ordinal)&&replacement.ParentKey is not null&&!tasks.Any(x=>x.Key.Equals(replacement.ParentKey,StringComparison.Ordinal)))throw new ArgumentException("Unknown parent task.",nameof(replacement));
        var args=new RTGanttTaskChangingEventArgs(original,replacement);TaskChanging?.Invoke(this,args);if(args.Cancel)return false;replacement=args.Proposed;
        if(!replacement.Key.Equals(original.Key,StringComparison.Ordinal))throw new InvalidOperationException("Task key cannot change.");if(replacement.End<=replacement.Start||replacement.Progress is <0 or >100)throw new InvalidOperationException("Proposed task is invalid.");
        var copy=tasks.ToArray();copy[index]=replacement;SetTasksPreservingState(copy,dependencies);TaskChanged?.Invoke(this,new(replacement));return true;
    }

    public bool ShiftTask(string key,TimeSpan delta)
    {
        var task=tasks.FirstOrDefault(x=>x.Key.Equals(key,StringComparison.Ordinal));return task is not null&&UpdateTask(task with{Start=task.Start+delta,End=task.End+delta});
    }

    public bool ResizeTask(string key,DateTime start,DateTime end)
    {
        var task=tasks.FirstOrDefault(x=>x.Key.Equals(key,StringComparison.Ordinal));return task is not null&&UpdateTask(task with{Start=start,End=end});
    }

    public bool SetProgress(string key,int progress)
    {
        var task=tasks.FirstOrDefault(x=>x.Key.Equals(key,StringComparison.Ordinal));return task is not null&&UpdateTask(task with{Progress=Math.Clamp(progress,0,100)});
    }

    private void SetTasksPreservingState(IEnumerable<RTGanttTask> value,IEnumerable<RTGanttDependency> links)
    {
        string? selectedKey=SelectedTask?.Key;var collapsedKeys=collapsed.ToArray();
        SetTasks(value,links);collapsed.UnionWith(collapsedKeys.Where(children.ContainsKey));Rebuild();
        if(selectedKey is not null)selected=visible.FindIndex(x=>x.Task.Key.Equals(selectedKey,StringComparison.Ordinal));
    }

    public void Toggle(string key){if(!children.ContainsKey(key))return;if(!collapsed.Add(key))collapsed.Remove(key);Rebuild();StructureChanged?.Invoke(this,EventArgs.Empty);}
    public void ExpandAll(){collapsed.Clear();Rebuild();StructureChanged?.Invoke(this,EventArgs.Empty);}
    public void CollapseAll(){collapsed.Clear();collapsed.UnionWith(children.Keys);Rebuild();StructureChanged?.Invoke(this,EventArgs.Empty);}

    private void Rebuild()
    {
        string? selectedKey=selected>=0&&selected<visible.Count?visible[selected].Task.Key:null;
        visible.Clear();var roots=tasks.Where(x=>x.ParentKey is null).OrderBy(x=>x.Start).ThenBy(x=>x.Title,StringComparer.CurrentCulture).ToArray();
        var stack=new Stack<(RTGanttTask Task,int Level)>();for(int i=roots.Length-1;i>=0;i--)stack.Push((roots[i],0));
        while(stack.TryPop(out var entry))
        {
            visible.Add(new(entry.Task,entry.Level));
            if(!collapsed.Contains(entry.Task.Key)&&children.TryGetValue(entry.Task.Key,out var list))for(int i=list.Count-1;i>=0;i--)stack.Push((list[i],entry.Level+1));
        }
        selected=selectedKey is null?-1:visible.FindIndex(x=>x.Task.Key.Equals(selectedKey,StringComparison.Ordinal));UpdateScroll();Invalidate();
    }

    private int HeaderHeight=>54;
    private double PixelsPerDay=>Scale switch{RTGanttScale.Day=>DayWidth,RTGanttScale.Week=>Math.Max(8,DayWidth/3d),_=>Math.Max(3,DayWidth/8d)};
    private int TimelineWidth=>Math.Max(1,(int)Math.Ceiling((RangeEnd-RangeStart).TotalDays*PixelsPerDay)+80);

    private void UpdateScroll(){AutoScrollMinSize=new Size(TreeWidth+TimelineWidth+24,HeaderHeight+visible.Count*RowHeight+16);}

    private void Changed(object? s,EventArgs e)=>Invalidate();

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;e.Graphics.Clear(t.Surface);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int sx=AutoScrollPosition.X,sy=AutoScrollPosition.Y;barBounds.Clear();rowBounds.Clear();
        var treeHeader=new Rectangle(sx,sy,TreeWidth,HeaderHeight);using(var hb=new SolidBrush(p.SurfaceAlt))e.Graphics.FillRectangle(hb,treeHeader);
        using(var headerFont=new Font(Font,FontStyle.Bold))TextRenderer.DrawText(e.Graphics,"Task",headerFont,Rectangle.Inflate(treeHeader,-10,0),t.Text,TextFormatFlags.VerticalCenter|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
        PaintTimelineHeader(e.Graphics,sx,sy);
        using var border=new Pen(t.Border);
        for(int i=0;i<visible.Count;i++)
        {
            var entry=visible[i];int y=sy+HeaderHeight+i*RowHeight;var row=new Rectangle(sx,y,TreeWidth+TimelineWidth,RowHeight);rowBounds[entry.Task.Key]=row;
            if(i%2==1){using var alt=new SolidBrush(p.SurfaceAlt);e.Graphics.FillRectangle(alt,row);}
            if(i==selected){using var sel=new SolidBrush(Color.FromArgb(32,t.Accent));e.Graphics.FillRectangle(sel,row);}
            e.Graphics.DrawLine(border,sx,y+RowHeight-1,sx+TreeWidth+TimelineWidth,y+RowHeight-1);
            PaintTaskLabel(e.Graphics,entry,sx,y);PaintTaskBar(e.Graphics,entry.Task,sx,y);
        }
        PaintDependencies(e.Graphics,sx,sy);
        e.Graphics.DrawLine(border,sx+TreeWidth,sy,sx+TreeWidth,sy+HeaderHeight+visible.Count*RowHeight);
    }

    private void PaintTimelineHeader(Graphics g,int sx,int sy)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;var r=new Rectangle(sx+TreeWidth,sy,TimelineWidth,HeaderHeight);using(var b=new SolidBrush(p.SurfaceAlt))g.FillRectangle(b,r);
        double px=PixelsPerDay;int days=Math.Max(1,(RangeEnd-RangeStart).Days);int step=Scale switch{RTGanttScale.Day=>1,RTGanttScale.Week=>7,_=>Math.Max(1,DateTime.DaysInMonth(RangeStart.Year,RangeStart.Month))};
        using var pen=new Pen(t.Border);
        for(int d=0;d<=days;d+=step)
        {
            DateTime date=RangeStart.AddDays(d);int x=sx+TreeWidth+(int)Math.Round(d*px);g.DrawLine(pen,x,sy,x,sy+HeaderHeight+visible.Count*RowHeight);
            string label=Scale==RTGanttScale.Month?RTCalendar.Format(date)[..7]:RTCalendar.Format(date);
            TextRenderer.DrawText(g,label,Font,new Rectangle(x+3,sy,Math.Max(50,(int)Math.Round(step*px)-6),HeaderHeight),p.MutedText,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
        }
    }

    private void PaintTaskLabel(Graphics g,VisibleTask entry,int sx,int y)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;int indent=12+entry.Level*18;bool branch=children.ContainsKey(entry.Task.Key);string marker=branch?(collapsed.Contains(entry.Task.Key)?"▸":"▾"):"•";
        var rect=new Rectangle(sx+indent,y,Math.Max(10,TreeWidth-indent-8),RowHeight);
        TextRenderer.DrawText(g,marker+" "+entry.Task.Title,Font,rect,entry.Level==0?t.Text:p.MutedText,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:0));
    }

    private void PaintTaskBar(Graphics g,RTGanttTask task,int sx,int y)
    {
        var t=RTThemeManager.Current;double px=PixelsPerDay;int left=sx+TreeWidth+(int)Math.Round((task.Start.Date-RangeStart).TotalDays*px);int right=sx+TreeWidth+(int)Math.Ceiling((task.End-RangeStart).TotalDays*px);
        int h=Math.Max(14,RowHeight-14);var r=new Rectangle(left,y+(RowHeight-h)/2,Math.Max(6,right-left),h);barBounds[task.Key]=r;
        Color accent=task.Accent??t.Accent;RTRenderer.Fill(g,r,5,accent,accent);
        if(task.Progress>0){var progress=new Rectangle(r.Left,r.Top,(int)Math.Round(r.Width*task.Progress/100d),r.Height);using var b=new SolidBrush(Color.FromArgb(55,Color.Black));g.FillRectangle(b,progress);}
        if(r.Width>50)TextRenderer.DrawText(g,task.Progress+"%",Font,r,t.AccentText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
    }

    private void PaintDependencies(Graphics g,int sx,int sy)
    {
        using var pen=new Pen(RTThemeManager.Profile.Palette.MutedText,1.5f){EndCap=System.Drawing.Drawing2D.LineCap.ArrowAnchor};
        foreach(var link in dependencies)
        {
            if(!barBounds.TryGetValue(link.PredecessorKey,out var a)||!barBounds.TryGetValue(link.SuccessorKey,out var b))continue;
            var start=new Point(a.Right,a.Top+a.Height/2);var end=new Point(b.Left,b.Top+b.Height/2);int mid=Math.Max(start.X+10,(start.X+end.X)/2);
            g.DrawLines(pen,new[]{start,new Point(mid,start.Y),new Point(mid,end.Y),end});
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);Focus();int hit=visible.FindIndex(v=>rowBounds.TryGetValue(v.Task.Key,out var r)&&r.Contains(e.Location));if(hit<0)return;selected=hit;Invalidate();SelectedTaskChanged?.Invoke(this,EventArgs.Empty);
        var entry=visible[hit];int relative=e.X-(AutoScrollPosition.X+12+entry.Level*18);if(relative<24&&children.ContainsKey(entry.Task.Key))Toggle(entry.Task.Key);
    }
    protected override void OnMouseDoubleClick(MouseEventArgs e){base.OnMouseDoubleClick(e);if(SelectedTask is RTGanttTask task)TaskActivated?.Invoke(this,new(task));}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(visible.Count==0)return base.ProcessCmdKey(ref msg,keyData);
        if(keyData==Keys.Up){selected=Math.Max(0,selected-1);Invalidate();SelectedTaskChanged?.Invoke(this,EventArgs.Empty);return true;}
        if(keyData==Keys.Down){selected=Math.Min(visible.Count-1,selected+1);Invalidate();SelectedTaskChanged?.Invoke(this,EventArgs.Empty);return true;}
        if(keyData==Keys.Left&&SelectedTask is RTGanttTask left&&children.ContainsKey(left.Key)){collapsed.Add(left.Key);Rebuild();return true;}
        if(keyData==Keys.Right&&SelectedTask is RTGanttTask right&&children.ContainsKey(right.Key)){collapsed.Remove(right.Key);Rebuild();return true;}
        if(keyData==Keys.Add&&SelectedTask is RTGanttTask plus){SetProgress(plus.Key,plus.Progress+5);return true;}
        if(keyData==Keys.Subtract&&SelectedTask is RTGanttTask minus){SetProgress(minus.Key,minus.Progress-5);return true;}
        if(keyData==(Keys.Control|Keys.Left)&&SelectedTask is RTGanttTask shiftLeft){ShiftTask(shiftLeft.Key,TimeSpan.FromDays(-1));return true;}
        if(keyData==(Keys.Control|Keys.Right)&&SelectedTask is RTGanttTask shiftRight){ShiftTask(shiftRight.Key,TimeSpan.FromDays(1));return true;}
        if(keyData==Keys.Enter&&SelectedTask is RTGanttTask current){TaskActivated?.Invoke(this,new(current));return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }

    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;RTCalendar.Changed-=Changed;}base.Dispose(disposing);}
}
