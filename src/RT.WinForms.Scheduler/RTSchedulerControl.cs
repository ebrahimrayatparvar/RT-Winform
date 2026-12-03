using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;

namespace RT.WinForms.Scheduler;

public enum RTSchedulerView{Month,Week,Day}
public enum RTRecurrenceFrequency{None,Daily,Weekly,Monthly,Yearly}
public sealed record RTRecurrenceRule(RTRecurrenceFrequency Frequency,int Interval=1,int? Count=null,DateTime? Until=null,IReadOnlyList<DayOfWeek>? DaysOfWeek=null)
{
    public int SafeInterval=>Math.Max(1,Interval);
}
public sealed record RTSchedulerResource(string Key,string Caption,Color? Accent=null);
public sealed record RTSchedulerOccurrence(RTSchedulerAppointment Appointment,DateTime Start,DateTime End);

public sealed record RTSchedulerAppointment(
    Guid Id,
    string Title,
    DateTime Start,
    DateTime End,
    Color? Accent=null,
    string? Location=null,
    object? Tag=null,
    RTRecurrenceRule? Recurrence=null,
    string? ResourceKey=null)
{
    public RTSchedulerAppointment(string title,DateTime start,DateTime end,Color? accent=null,string? location=null,object? tag=null,RTRecurrenceRule? recurrence=null,string? resourceKey=null)
        :this(Guid.NewGuid(),title,start,end,accent,location,tag,recurrence,resourceKey){}
}

public sealed class RTSchedulerAppointmentEventArgs:EventArgs
{
    public RTSchedulerAppointment Appointment{get;}
    public DateTime OccurrenceStart{get;}
    public DateTime OccurrenceEnd{get;}
    public RTSchedulerAppointmentEventArgs(RTSchedulerAppointment appointment,DateTime occurrenceStart,DateTime occurrenceEnd){Appointment=appointment;OccurrenceStart=occurrenceStart;OccurrenceEnd=occurrenceEnd;}
    public RTSchedulerAppointmentEventArgs(RTSchedulerAppointment appointment):this(appointment,appointment.Start,appointment.End){}
}

public sealed class RTSchedulerAppointmentChangingEventArgs:CancelEventArgs
{
    public RTSchedulerAppointment Original{get;}
    public RTSchedulerAppointment Proposed{get;set;}
    public RTSchedulerAppointmentChangingEventArgs(RTSchedulerAppointment original,RTSchedulerAppointment proposed){Original=original;Proposed=proposed;}
}

public sealed class RTSchedulerDateEventArgs:EventArgs
{
    public DateTime Date{get;}
    public RTSchedulerDateEventArgs(DateTime date)=>Date=date;
}

public class RTSchedulerControl:Control
{
    private readonly List<RTSchedulerAppointment> appointments=new();
    private readonly List<(Rectangle Bounds,RTSchedulerOccurrence Occurrence)> appointmentHits=new();
    private RTSchedulerResource[] resources=Array.Empty<RTSchedulerResource>();
    private readonly List<(Rectangle Bounds,DateTime Date)> dateHits=new();
    private RTSchedulerView view=RTSchedulerView.Month;
    private DateTime displayDate=DateTime.Today;
    private DayOfWeek firstDayOfWeek=DayOfWeek.Saturday;
    private int startHour=7,endHour=20,timeScaleMinutes=60;
    private RTSchedulerAppointment? selected;

    [DefaultValue(RTSchedulerView.Month)]
    public RTSchedulerView View{get=>view;set{if(view==value)return;view=value;Invalidate();ViewChanged?.Invoke(this,EventArgs.Empty);}}

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime DisplayDate{get=>displayDate;set{var d=value.Date;if(displayDate==d)return;displayDate=d;Invalidate();DisplayDateChanged?.Invoke(this,EventArgs.Empty);}}

    [DefaultValue(DayOfWeek.Saturday)]public DayOfWeek FirstDayOfWeek{get=>firstDayOfWeek;set{firstDayOfWeek=value;Invalidate();}}
    [DefaultValue(7)]public int StartHour{get=>startHour;set{if(value<0||value>23||value>=endHour)throw new ArgumentOutOfRangeException(nameof(value));startHour=value;Invalidate();}}
    [DefaultValue(20)]public int EndHour{get=>endHour;set{if(value<1||value>24||value<=startHour)throw new ArgumentOutOfRangeException(nameof(value));endHour=value;Invalidate();}}
    [DefaultValue(60)]public int TimeScaleMinutes{get=>timeScaleMinutes;set{if(value is <15 or >240||1440%value!=0)throw new ArgumentOutOfRangeException(nameof(value));timeScaleMinutes=value;Invalidate();}}
    [Browsable(false)]public RTSchedulerAppointment? SelectedAppointment=>selected;
    [Browsable(false)]public IReadOnlyList<RTSchedulerAppointment> Appointments=>appointments;
    [Browsable(false)]public IReadOnlyList<RTSchedulerResource> Resources=>resources;

    public event EventHandler? ViewChanged;
    public event EventHandler? DisplayDateChanged;
    public event EventHandler<RTSchedulerAppointmentEventArgs>? AppointmentActivated;
    public event EventHandler<RTSchedulerDateEventArgs>? DateActivated;
    public event EventHandler? SelectedAppointmentChanged;
    public event EventHandler<RTSchedulerAppointmentChangingEventArgs>? AppointmentChanging;
    public event EventHandler<RTSchedulerAppointmentEventArgs>? AppointmentChanged;

    public RTSchedulerControl()
    {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        TabStop=true;Size=new Size(780,520);RTThemeManager.Changed+=Changed;RTCalendar.Changed+=Changed;
    }

    public void SetAppointments(IEnumerable<RTSchedulerAppointment> value)
    {
        appointments.Clear();
        foreach(var item in value??throw new ArgumentNullException(nameof(value)))
        {
            if(item.End<=item.Start)throw new ArgumentException("Appointment end must be after start.");
            if(appointments.Any(x=>x.Id==item.Id))throw new ArgumentException("Appointment IDs must be unique.");
            appointments.Add(item);
        }
        selected=null;Invalidate();
    }

    public void SetResources(IEnumerable<RTSchedulerResource> value)
    {
        resources=value?.ToArray()??throw new ArgumentNullException(nameof(value));
        if(resources.Any(r=>string.IsNullOrWhiteSpace(r.Key))||resources.Select(r=>r.Key).Distinct(StringComparer.Ordinal).Count()!=resources.Length)throw new ArgumentException("Resource keys must be nonempty and unique.");
        Invalidate();
    }

    public void AddAppointment(RTSchedulerAppointment item)
    {
        ArgumentNullException.ThrowIfNull(item);if(item.End<=item.Start)throw new ArgumentException("Appointment end must be after start.");if(appointments.Any(x=>x.Id==item.Id))throw new ArgumentException("Duplicate appointment ID.");
        appointments.Add(item);Invalidate();
    }

    public bool UpdateAppointment(RTSchedulerAppointment replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);if(replacement.End<=replacement.Start)throw new ArgumentException("Appointment end must be after start.",nameof(replacement));
        int index=appointments.FindIndex(x=>x.Id==replacement.Id);if(index<0)return false;var original=appointments[index];
        var args=new RTSchedulerAppointmentChangingEventArgs(original,replacement);AppointmentChanging?.Invoke(this,args);if(args.Cancel)return false;
        replacement=args.Proposed;if(replacement.Id!=original.Id)throw new InvalidOperationException("Appointment ID cannot change.");if(replacement.End<=replacement.Start)throw new InvalidOperationException("Proposed appointment end must be after start.");
        appointments[index]=replacement;if(selected?.Id==replacement.Id)selected=replacement;Invalidate();AppointmentChanged?.Invoke(this,new(replacement));return true;
    }

    public bool MoveAppointment(Guid id,TimeSpan delta,string? resourceKey=null)
    {
        var item=appointments.FirstOrDefault(x=>x.Id==id);if(item is null)return false;
        return UpdateAppointment(item with{Start=item.Start+delta,End=item.End+delta,ResourceKey=resourceKey??item.ResourceKey});
    }

    public bool ResizeAppointment(Guid id,DateTime newStart,DateTime newEnd)
    {
        var item=appointments.FirstOrDefault(x=>x.Id==id);if(item is null)return false;
        return UpdateAppointment(item with{Start=newStart,End=newEnd});
    }

    public IReadOnlyList<RTSchedulerOccurrence> GetOccurrences(DateTime from,DateTime to)
    {
        if(to<=from)throw new ArgumentException("Occurrence range end must be after start.");
        return Occurrences(from,to).OrderBy(x=>x.Start).ThenBy(x=>x.Appointment.Title,StringComparer.CurrentCulture).ToArray();
    }

    public bool RemoveAppointment(Guid id)
    {
        int i=appointments.FindIndex(x=>x.Id==id);if(i<0)return false;bool wasSelected=selected?.Id==id;appointments.RemoveAt(i);if(wasSelected){selected=null;SelectedAppointmentChanged?.Invoke(this,EventArgs.Empty);}Invalidate();return true;
    }

    public void Today()=>DisplayDate=DateTime.Today;
    public void Next()=>DisplayDate=View switch{RTSchedulerView.Month=>AddDisplayMonths(DisplayDate,1),RTSchedulerView.Week=>DisplayDate.AddDays(7),_=>DisplayDate.AddDays(1)};
    public void Previous()=>DisplayDate=View switch{RTSchedulerView.Month=>AddDisplayMonths(DisplayDate,-1),RTSchedulerView.Week=>DisplayDate.AddDays(-7),_=>DisplayDate.AddDays(-1)};

    private static DateTime AddDisplayMonths(DateTime value,int months)
    {
        if(RTCalendar.DisplayCalendar==RTCalendarKind.Gregorian)return value.AddMonths(months);
        var p=new PersianCalendar();int y=p.GetYear(value),m=p.GetMonth(value)+months;
        while(m>12){m-=12;y++;}while(m<1){m+=12;y--;}
        int day=Math.Min(p.GetDayOfMonth(value),p.GetDaysInMonth(y,m));
        return p.ToDateTime(y,m,day,0,0,0,0);
    }

    private void Changed(object? s,EventArgs e)=>Invalidate();

    private IEnumerable<RTSchedulerOccurrence> Occurrences(DateTime from,DateTime to)
    {
        foreach(var item in appointments)
        {
            foreach(var occurrence in Expand(item,from,to))yield return occurrence;
        }
    }

    private static IEnumerable<RTSchedulerOccurrence> Expand(RTSchedulerAppointment item,DateTime from,DateTime to)
    {
        var rule=item.Recurrence;
        if(rule is null||rule.Frequency==RTRecurrenceFrequency.None)
        {
            if(item.Start<to&&item.End>from)yield return new(item,item.Start,item.End);
            yield break;
        }
        var duration=item.End-item.Start;int emitted=0,limit=rule.Count??int.MaxValue;DateTime? until=rule.Until?.Date.AddDays(1).AddTicks(-1);
        bool Accept(DateTime start)=>start>=item.Start&&start<= (until??DateTime.MaxValue)&&emitted<limit;
        bool Yieldable(DateTime start)=>start<to&&start+duration>from;
        const int hardLimit=10000;
        if(rule.Frequency==RTRecurrenceFrequency.Weekly&&rule.DaysOfWeek is {Count:>0})
        {
            var days=rule.DaysOfWeek.Distinct().OrderBy(x=>(int)x).ToArray();
            DateTime week0=item.Start.Date.AddDays(-(int)item.Start.DayOfWeek);
            for(int w=0,guard=0;guard<hardLimit&&emitted<limit;w++,guard++)
            {
                DateTime week=week0.AddDays(w*7*rule.SafeInterval);if(week>to&&emitted>0)yield break;
                foreach(var day in days)
                {
                    var start=week.AddDays((int)day).Add(item.Start.TimeOfDay);if(start<item.Start)continue;if(!Accept(start))yield break;
                    emitted++;if(Yieldable(start))yield return new(item,start,start+duration);
                }
            }
            yield break;
        }
        for(int i=0;i<hardLimit&&emitted<limit;i++)
        {
            DateTime start;
            try{start=rule.Frequency switch{RTRecurrenceFrequency.Daily=>item.Start.AddDays((long)i*rule.SafeInterval),RTRecurrenceFrequency.Weekly=>item.Start.AddDays((long)i*7*rule.SafeInterval),RTRecurrenceFrequency.Monthly=>item.Start.AddMonths(i*rule.SafeInterval),RTRecurrenceFrequency.Yearly=>item.Start.AddYears(i*rule.SafeInterval),_=>item.Start};}
            catch(ArgumentOutOfRangeException){yield break;}
            if(!Accept(start))yield break;emitted++;
            if(start>=to&&i>0)yield break;if(Yieldable(start))yield return new(item,start,start+duration);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);appointmentHits.Clear();dateHits.Clear();
        var t=RTThemeManager.Current;e.Graphics.Clear(t.Surface);
        if(Width<120||Height<100)return;
        if(View==RTSchedulerView.Month)PaintMonth(e.Graphics);
        else PaintTimeView(e.Graphics,View==RTSchedulerView.Day?1:7);
    }

    private (DateTime Start,DateTime End,string Caption) DisplayMonth()
    {
        if(RTCalendar.DisplayCalendar==RTCalendarKind.Gregorian)
        {
            var gregorianStart=new DateTime(DisplayDate.Year,DisplayDate.Month,1);return(gregorianStart,gregorianStart.AddMonths(1),gregorianStart.ToString("MMMM yyyy",CultureInfo.CurrentCulture));
        }
        var p=new PersianCalendar();int y=p.GetYear(DisplayDate),m=p.GetMonth(DisplayDate);var persianStart=p.ToDateTime(y,m,1,0,0,0,0);var end=m==12?p.ToDateTime(y+1,1,1,0,0,0,0):p.ToDateTime(y,m+1,1,0,0,0,0);
        return(persianStart,end,$"{PersianMonthName(m)} {y}");
    }

    private static string PersianMonthName(int month)=>new[]{"فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"}[month-1];
    private static string PersianDayName(DayOfWeek day)=>day switch{DayOfWeek.Saturday=>"ش",DayOfWeek.Sunday=>"ی",DayOfWeek.Monday=>"د",DayOfWeek.Tuesday=>"س",DayOfWeek.Wednesday=>"چ",DayOfWeek.Thursday=>"پ",_=>"ج"};

    private void PaintMonth(Graphics g)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;var month=DisplayMonth();
        int header=44,weekHeader=28;var body=new Rectangle(0,header+weekHeader,Width,Height-header-weekHeader);
        using(var titleFont=new Font(Font,FontStyle.Bold))TextRenderer.DrawText(g,month.Caption,titleFont,new Rectangle(12,0,Width-24,header),t.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
        int startOffset=((int)month.Start.DayOfWeek-(int)FirstDayOfWeek+7)%7;DateTime gridStart=month.Start.AddDays(-startOffset);
        int cellW=Math.Max(1,Width/7),cellH=Math.Max(1,body.Height/6);
        for(int col=0;col<7;col++)
        {
            var day=gridStart.AddDays(col);string name=RTCalendar.DisplayCalendar==RTCalendarKind.Persian?PersianDayName(day.DayOfWeek):CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek);
            int visualCol=RightToLeft==RightToLeft.Yes?6-col:col;
            TextRenderer.DrawText(g,name,Font,new Rectangle(visualCol*cellW,header,cellW,weekHeader),p.MutedText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        using var border=new Pen(t.Border);
        for(int row=0;row<6;row++)for(int col=0;col<7;col++)
        {
            var day=gridStart.AddDays(row*7+col);int visualCol=RightToLeft==RightToLeft.Yes?6-col:col;var r=new Rectangle(visualCol*cellW,body.Top+row*cellH,visualCol==6?Width-visualCol*cellW:cellW,row==5?body.Bottom-(body.Top+row*cellH):cellH);
            dateHits.Add((r,day));bool current=day>=month.Start&&day<month.End;
            using(var bg=new SolidBrush(day==DateTime.Today?p.Hover:current?t.Surface:p.SurfaceAlt))g.FillRectangle(bg,r);g.DrawRectangle(border,r);
            string label=RTCalendar.DisplayCalendar==RTCalendarKind.Persian?new PersianCalendar().GetDayOfMonth(day).ToString(CultureInfo.InvariantCulture):day.Day.ToString(CultureInfo.CurrentCulture);
            TextRenderer.DrawText(g,label,Font,new Rectangle(r.Left+5,r.Top+3,r.Width-10,20),current?t.Text:p.MutedText,TextFormatFlags.Right);
            PaintMonthAppointments(g,day,r);
        }
    }

    private void PaintMonthAppointments(Graphics g,DateTime day,Rectangle cell)
    {
        var t=RTThemeManager.Current;var list=Occurrences(day.Date,day.Date.AddDays(1)).OrderBy(a=>a.Start).Take(3).ToArray();int y=cell.Top+24;
        foreach(var occurrence in list)
        {
            var item=occurrence.Appointment;
            var r=new Rectangle(cell.Left+4,y,Math.Max(4,cell.Width-8),18);Color accent=item.Accent??t.Accent;using var b=new SolidBrush(RTRenderer.Blend(accent,t.Surface,.15));g.FillRectangle(b,r);
            TextRenderer.DrawText(g,item.Title,Font,Rectangle.Inflate(r,-4,0),t.AccentText,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);appointmentHits.Add((r,occurrence));y+=20;
        }
    }

    private DateTime WeekStart()
    {
        int delta=((int)DisplayDate.DayOfWeek-(int)FirstDayOfWeek+7)%7;return DisplayDate.AddDays(-delta).Date;
    }

    private void PaintTimeView(Graphics g,int days)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;int header=52,timeWidth=64;DateTime first=days==1?DisplayDate.Date:WeekStart();
        int resourceCount=Math.Max(1,resources.Length),laneCount=days*resourceCount,laneW=Math.Max(1,(Width-timeWidth)/laneCount),slots=(EndHour-StartHour)*60/TimeScaleMinutes,slotH=Math.Max(24,(Height-header)/Math.Max(1,slots));
        using var border=new Pen(t.Border);
        for(int d=0;d<days;d++)for(int ri=0;ri<resourceCount;ri++)
        {
            DateTime date=first.AddDays(d);int logicalLane=d*resourceCount+ri;int lane=RightToLeft==RightToLeft.Yes?laneCount-1-logicalLane:logicalLane;var hr=new Rectangle(timeWidth+lane*laneW,0,lane==laneCount-1?Width-(timeWidth+lane*laneW):laneW,header);
            string caption=RTCalendar.Format(date)+(resources.Length>0?"\n"+resources[ri].Caption:string.Empty);
            TextRenderer.DrawText(g,caption,Font,hr,date.Date==DateTime.Today?t.Accent:t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
            dateHits.Add((hr,date));
        }
        for(int slot=0;slot<slots;slot++)
        {
            var time=TimeSpan.FromHours(StartHour)+TimeSpan.FromMinutes(slot*TimeScaleMinutes);int y=header+slot*slotH;
            TextRenderer.DrawText(g,DateTime.Today.Add(time).ToString("HH:mm"),Font,new Rectangle(2,y,timeWidth-6,slotH),p.MutedText,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
            for(int lane=0;lane<laneCount;lane++){var r=new Rectangle(timeWidth+lane*laneW,y,lane==laneCount-1?Width-(timeWidth+lane*laneW):laneW,slotH);g.DrawRectangle(border,r);}
        }
        foreach(var occurrence in Occurrences(first,first.AddDays(days)))
        {
            var item=occurrence.Appointment;int d=(occurrence.Start.Date-first).Days;if(d<0||d>=days)continue;
            int ri=0;if(resources.Length>0&&item.ResourceKey is not null){int found=Array.FindIndex(resources,r=>r.Key.Equals(item.ResourceKey,StringComparison.Ordinal));if(found>=0)ri=found;}
            double startMinutes=Math.Max(StartHour*60,occurrence.Start.TimeOfDay.TotalMinutes),endMinutes=Math.Min(EndHour*60,occurrence.End.TimeOfDay.TotalMinutes);if(endMinutes<=startMinutes)continue;
            int logicalLane=d*resourceCount+ri,lane=RightToLeft==RightToLeft.Yes?laneCount-1-logicalLane:logicalLane,x=timeWidth+lane*laneW+3,y=header+(int)((startMinutes-StartHour*60)/TimeScaleMinutes*slotH)+2;
            int h=Math.Max(20,(int)((endMinutes-startMinutes)/TimeScaleMinutes*slotH)-4);var r=new Rectangle(x,y,Math.Max(6,laneW-6),h);
            Color accent=item.Accent??(resources.Length>ri?resources[ri].Accent:null)??t.Accent;RTRenderer.Fill(g,r,5,accent,accent);TextRenderer.DrawText(g,item.Title,Font,Rectangle.Inflate(r,-5,-3),t.AccentText,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);appointmentHits.Add((r,occurrence));
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);Focus();var hit=appointmentHits.LastOrDefault(x=>x.Bounds.Contains(e.Location));
        var next=hit.Occurrence?.Appointment; if(!Equals(selected,next)){selected=next;Invalidate();SelectedAppointmentChanged?.Invoke(this,EventArgs.Empty);}
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var hit=appointmentHits.LastOrDefault(x=>x.Bounds.Contains(e.Location));if(hit.Occurrence is RTSchedulerOccurrence occurrence){AppointmentActivated?.Invoke(this,new(occurrence.Appointment,occurrence.Start,occurrence.End));return;}
        var date=dateHits.LastOrDefault(x=>x.Bounds.Contains(e.Location));if(date.Bounds!=Rectangle.Empty)DateActivated?.Invoke(this,new(date.Date));
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(keyData==Keys.PageDown){Next();return true;}if(keyData==Keys.PageUp){Previous();return true;}if(keyData==(Keys.Control|Keys.T)){Today();return true;}
        if(keyData==Keys.D1){View=RTSchedulerView.Day;return true;}if(keyData==Keys.D2){View=RTSchedulerView.Week;return true;}if(keyData==Keys.D3){View=RTSchedulerView.Month;return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }

    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;RTCalendar.Changed-=Changed;}base.Dispose(disposing);}
}
