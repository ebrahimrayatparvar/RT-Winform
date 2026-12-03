using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;

namespace RT.WinForms.Scheduler;

public enum RTSchedulerView{Month,Week,Day}

public sealed record RTSchedulerAppointment(
    Guid Id,
    string Title,
    DateTime Start,
    DateTime End,
    Color? Accent=null,
    string? Location=null,
    object? Tag=null)
{
    public RTSchedulerAppointment(string title,DateTime start,DateTime end,Color? accent=null,string? location=null,object? tag=null)
        :this(Guid.NewGuid(),title,start,end,accent,location,tag){}
}

public sealed class RTSchedulerAppointmentEventArgs:EventArgs
{
    public RTSchedulerAppointment Appointment{get;}
    public RTSchedulerAppointmentEventArgs(RTSchedulerAppointment appointment)=>Appointment=appointment;
}

public sealed class RTSchedulerDateEventArgs:EventArgs
{
    public DateTime Date{get;}
    public RTSchedulerDateEventArgs(DateTime date)=>Date=date;
}

public class RTSchedulerControl:Control
{
    private readonly List<RTSchedulerAppointment> appointments=new();
    private readonly List<(Rectangle Bounds,RTSchedulerAppointment Appointment)> appointmentHits=new();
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

    public event EventHandler? ViewChanged;
    public event EventHandler? DisplayDateChanged;
    public event EventHandler<RTSchedulerAppointmentEventArgs>? AppointmentActivated;
    public event EventHandler<RTSchedulerDateEventArgs>? DateActivated;
    public event EventHandler? SelectedAppointmentChanged;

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

    public void AddAppointment(RTSchedulerAppointment item)
    {
        ArgumentNullException.ThrowIfNull(item);if(item.End<=item.Start)throw new ArgumentException("Appointment end must be after start.");if(appointments.Any(x=>x.Id==item.Id))throw new ArgumentException("Duplicate appointment ID.");
        appointments.Add(item);Invalidate();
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
            var start=new DateTime(DisplayDate.Year,DisplayDate.Month,1);return(start,start.AddMonths(1),start.ToString("MMMM yyyy",CultureInfo.CurrentCulture));
        }
        var p=new PersianCalendar();int y=p.GetYear(DisplayDate),m=p.GetMonth(DisplayDate);var start=p.ToDateTime(y,m,1,0,0,0,0);var end=m==12?p.ToDateTime(y+1,1,1,0,0,0,0):p.ToDateTime(y,m+1,1,0,0,0,0);
        return(start,end,$"{PersianMonthName(m)} {y}");
    }

    private static string PersianMonthName(int month)=>new[]{"فروردین","اردیبهشت","خرداد","تیر","مرداد","شهریور","مهر","آبان","آذر","دی","بهمن","اسفند"}[month-1];

    private void PaintMonth(Graphics g)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;var month=DisplayMonth();
        int header=44,weekHeader=28;var body=new Rectangle(0,header+weekHeader,Width,Height-header-weekHeader);
        TextRenderer.DrawText(g,month.Caption,new Font(Font,FontStyle.Bold),new Rectangle(12,0,Width-24,header),t.Text,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter);
        int startOffset=((int)month.Start.DayOfWeek-(int)FirstDayOfWeek+7)%7;DateTime gridStart=month.Start.AddDays(-startOffset);
        int cellW=Math.Max(1,Width/7),cellH=Math.Max(1,body.Height/6);
        for(int col=0;col<7;col++)
        {
            var day=gridStart.AddDays(col);string name=CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek);
            TextRenderer.DrawText(g,name,Font,new Rectangle(col*cellW,header,cellW,weekHeader),p.MutedText,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
        using var border=new Pen(t.Border);
        for(int row=0;row<6;row++)for(int col=0;col<7;col++)
        {
            var day=gridStart.AddDays(row*7+col);var r=new Rectangle(col*cellW,body.Top+row*cellH,col==6?Width-col*cellW:cellW,row==5?body.Bottom-(body.Top+row*cellH):cellH);
            dateHits.Add((r,day));bool current=day>=month.Start&&day<month.End;
            using(var bg=new SolidBrush(day==DateTime.Today?p.Hover:current?t.Surface:p.SurfaceAlt))g.FillRectangle(bg,r);g.DrawRectangle(border,r);
            string label=RTCalendar.DisplayCalendar==RTCalendarKind.Persian?new PersianCalendar().GetDayOfMonth(day).ToString(CultureInfo.InvariantCulture):day.Day.ToString(CultureInfo.CurrentCulture);
            TextRenderer.DrawText(g,label,Font,new Rectangle(r.Left+5,r.Top+3,r.Width-10,20),current?t.Text:p.MutedText,TextFormatFlags.Right);
            PaintMonthAppointments(g,day,r);
        }
    }

    private void PaintMonthAppointments(Graphics g,DateTime day,Rectangle cell)
    {
        var t=RTThemeManager.Current;var list=appointments.Where(a=>a.Start.Date<=day&&a.End.Date>=day).OrderBy(a=>a.Start).Take(3).ToArray();int y=cell.Top+24;
        foreach(var item in list)
        {
            var r=new Rectangle(cell.Left+4,y,Math.Max(4,cell.Width-8),18);Color accent=item.Accent??t.Accent;using var b=new SolidBrush(RTRenderer.Blend(accent,t.Surface,.15));g.FillRectangle(b,r);
            TextRenderer.DrawText(g,item.Title,Font,Rectangle.Inflate(r,-4,0),t.AccentText,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);appointmentHits.Add((r,item));y+=20;
        }
    }

    private DateTime WeekStart()
    {
        int delta=((int)DisplayDate.DayOfWeek-(int)FirstDayOfWeek+7)%7;return DisplayDate.AddDays(-delta).Date;
    }

    private void PaintTimeView(Graphics g,int days)
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;int header=52,timeWidth=64;DateTime first=days==1?DisplayDate.Date:WeekStart();
        int dayW=Math.Max(1,(Width-timeWidth)/days),slots=(EndHour-StartHour)*60/TimeScaleMinutes,slotH=Math.Max(24,(Height-header)/Math.Max(1,slots));
        using var border=new Pen(t.Border);
        for(int d=0;d<days;d++)
        {
            DateTime date=first.AddDays(d);var hr=new Rectangle(timeWidth+d*dayW,0,d==days-1?Width-(timeWidth+d*dayW):dayW,header);
            TextRenderer.DrawText(g,RTCalendar.Format(date),Font,hr,date.Date==DateTime.Today?t.Accent:t.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
            dateHits.Add((hr,date));
        }
        for(int slot=0;slot<slots;slot++)
        {
            var time=TimeSpan.FromHours(StartHour)+TimeSpan.FromMinutes(slot*TimeScaleMinutes);int y=header+slot*slotH;
            TextRenderer.DrawText(g,DateTime.Today.Add(time).ToString("HH:mm"),Font,new Rectangle(2,y,timeWidth-6,slotH),p.MutedText,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
            for(int d=0;d<days;d++){var r=new Rectangle(timeWidth+d*dayW,y,d==days-1?Width-(timeWidth+d*dayW):dayW,slotH);g.DrawRectangle(border,r);}
        }
        foreach(var item in appointments.Where(a=>a.Start<first.AddDays(days)&&a.End>first))
        {
            int d=(item.Start.Date-first).Days;if(d<0||d>=days)continue;
            double startMinutes=Math.Max(StartHour*60,item.Start.TimeOfDay.TotalMinutes),endMinutes=Math.Min(EndHour*60,item.End.TimeOfDay.TotalMinutes);
            if(endMinutes<=startMinutes)continue;
            int x=timeWidth+d*dayW+3,y=header+(int)((startMinutes-StartHour*60)/TimeScaleMinutes*slotH)+2;
            int h=Math.Max(20,(int)((endMinutes-startMinutes)/TimeScaleMinutes*slotH)-4);var r=new Rectangle(x,y,Math.Max(6,dayW-6),h);
            Color accent=item.Accent??t.Accent;RTRenderer.Fill(g,r,5,accent,accent);TextRenderer.DrawText(g,item.Title,Font,Rectangle.Inflate(r,-5,-3),t.AccentText,TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);appointmentHits.Add((r,item));
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);Focus();var hit=appointmentHits.LastOrDefault(x=>x.Bounds.Contains(e.Location));
        var next=hit.Appointment; if(!Equals(selected,next)){selected=next;Invalidate();SelectedAppointmentChanged?.Invoke(this,EventArgs.Empty);}
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        var ap=appointmentHits.LastOrDefault(x=>x.Bounds.Contains(e.Location)).Appointment;if(ap is not null){AppointmentActivated?.Invoke(this,new(ap));return;}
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
