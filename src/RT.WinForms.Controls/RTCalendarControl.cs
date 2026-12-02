using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTCalendarControl : UserControl
{
    private DateTime selected = DateTime.Today;
    private DateTime month = DateTime.Today;
    private readonly TableLayoutPanel table = new() { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 7 };
    private readonly Label title = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
    private readonly FlowLayoutPanel header = new() { Dock = DockStyle.Top, Height = 42, WrapContents = false };
    private readonly RTButton prev = new() { Text = "‹", Width = 42 };
    private readonly RTButton next = new() { Text = "›", Width = 42 };
    private readonly RTButton[] days = new RTButton[42];
    private readonly Label[] weekdays = new Label[7];
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Value { get => selected; set { if (selected == value.Date) return; selected = value.Date; month = selected; Rebuild(); ValueChanged?.Invoke(this, EventArgs.Empty); } }
    public event EventHandler? ValueChanged;
    public RTCalendarControl()
    {
        Size = new Size(350, 310);
        for (int i=0;i<7;i++) { table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/7)); table.RowStyles.Add(new RowStyle(SizeType.Percent,100f/7)); }
        for (int i=0;i<7;i++) { weekdays[i]=new Label { Dock=DockStyle.Fill, TextAlign=ContentAlignment.MiddleCenter }; table.Controls.Add(weekdays[i],i,0); }
        for (int i=0;i<42;i++) { var button=new RTButton { Dock=DockStyle.Fill, Margin=new Padding(1), VisualStyle=RTButtonStyle.Flat }; button.Click+=(_,_)=>{ if(button.Tag is DateTime date) Value=date; }; days[i]=button; table.Controls.Add(button,i%7,i/7+1); }
        title.Width=190; header.Controls.AddRange(new Control[]{prev,title,next});
        Controls.Add(table); Controls.Add(header);
        prev.Click+=(_,_)=>MoveMonth(-1); next.Click+=(_,_)=>MoveMonth(1);
        RTCalendar.Changed+=Changed; RTThemeManager.Changed+=Changed; Rebuild();
    }
    private Calendar ActiveCalendar => RTCalendar.DisplayCalendar==RTCalendarKind.Persian ? new PersianCalendar() : new GregorianCalendar();
    private void Changed(object? sender,EventArgs e)=>Rebuild();
    private void MoveMonth(int offset) { try { var c=ActiveCalendar; month=c.AddMonths(c.ToDateTime(c.GetYear(month),c.GetMonth(month),1,0,0,0,0),offset); Rebuild(); } catch(ArgumentException) { } }
    private void Rebuild()
    {
        var c=ActiveCalendar;
        if(month<c.MinSupportedDateTime||month>c.MaxSupportedDateTime) month=DateTime.Today;
        int y=c.GetYear(month), m=c.GetMonth(month);
        var first=c.ToDateTime(y,m,1,0,0,0,0);
        bool persian=RTCalendar.DisplayCalendar==RTCalendarKind.Persian;
        int start=persian?6:0, offset=((int)first.DayOfWeek-start+7)%7;
        title.Text=FormattableString.Invariant($"{y:0000}/{m:00}");
        var t=RTThemeManager.Current; BackColor=t.Surface; ForeColor=t.Text; title.ForeColor=t.Text;
        string[] names=persian?new[]{"ش","ی","د","س","چ","پ","ج"}:new[]{"Sun","Mon","Tue","Wed","Thu","Fri","Sat"};
        int count=c.GetDaysInMonth(y,m);
        for(int i=0;i<7;i++){weekdays[i].Text=names[i];weekdays[i].ForeColor=t.Text;}
        for(int i=0;i<42;i++){var b=days[i];int d=i-offset+1;bool valid=d>=1&&d<=count;b.Enabled=valid;b.Tag=valid?first.AddDays(d-1):null;b.Text=valid?d.ToString(CultureInfo.InvariantCulture):"";b.VisualStyle=valid&&first.AddDays(d-1)==selected?RTButtonStyle.Primary:RTButtonStyle.Flat;}
    }
    protected override void Dispose(bool disposing){if(disposing){RTCalendar.Changed-=Changed;RTThemeManager.Changed-=Changed;}base.Dispose(disposing);}
}