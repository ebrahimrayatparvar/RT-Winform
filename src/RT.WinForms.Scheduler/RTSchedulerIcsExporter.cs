using System.Text;

namespace RT.WinForms.Scheduler;

public static class RTSchedulerIcsExporter
{
    public static void Write(Stream output,IEnumerable<RTSchedulerAppointment> appointments,string productId="-//RT WinForms//Scheduler//EN")
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(appointments);if(!output.CanWrite)throw new ArgumentException("Output stream must be writable.",nameof(output));
        using var writer=new StreamWriter(output,new UTF8Encoding(false),1024,true){NewLine="
"};
        writer.WriteLine("BEGIN:VCALENDAR");writer.WriteLine("VERSION:2.0");writer.WriteLine("CALSCALE:GREGORIAN");writer.WriteLine("PRODID:"+Escape(productId));
        foreach(var item in appointments)
        {
            if(item.End<=item.Start)continue;
            writer.WriteLine("BEGIN:VEVENT");
            writer.WriteLine("UID:"+item.Id.ToString("D")+"@rt-winforms");
            writer.WriteLine("DTSTAMP:"+Utc(DateTime.UtcNow));
            WriteDate(writer,"DTSTART",item.Start);WriteDate(writer,"DTEND",item.End);
            writer.WriteLine("SUMMARY:"+Escape(item.Title));
            if(!string.IsNullOrWhiteSpace(item.Location))writer.WriteLine("LOCATION:"+Escape(item.Location));
            if(!string.IsNullOrWhiteSpace(item.ResourceKey))writer.WriteLine("X-RT-RESOURCE:"+Escape(item.ResourceKey));
            if(item.Recurrence is RTRecurrenceRule recurrence&&recurrence.Frequency!=RTRecurrenceFrequency.None)writer.WriteLine("RRULE:"+Rule(recurrence,item.Start));
            writer.WriteLine("END:VEVENT");
        }
        writer.WriteLine("END:VCALENDAR");writer.Flush();
    }

    public static void Write(string path,IEnumerable<RTSchedulerAppointment> appointments,string productId="-//RT WinForms//Scheduler//EN")
    {using var stream=File.Create(path);Write(stream,appointments,productId);}

    private static void WriteDate(TextWriter writer,string name,DateTime value)
    {
        if(value.Kind==DateTimeKind.Utc)writer.WriteLine(name+":"+Utc(value));
        else writer.WriteLine(name+":"+value.ToString("yyyyMMdd'T'HHmmss",System.Globalization.CultureInfo.InvariantCulture));
    }

    private static string Utc(DateTime value)=>value.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'",System.Globalization.CultureInfo.InvariantCulture);

    private static string Rule(RTRecurrenceRule rule,DateTime start)
    {
        var b=new StringBuilder("FREQ=").Append(rule.Frequency.ToString().ToUpperInvariant()).Append(";INTERVAL=").Append(rule.SafeInterval);
        if(rule.Count is int count&&count>0)b.Append(";COUNT=").Append(count);
        else if(rule.Until is DateTime until)b.Append(";UNTIL=").Append(Utc(until));
        if(rule.Frequency==RTRecurrenceFrequency.Weekly&&rule.DaysOfWeek is {Count:>0})
            b.Append(";BYDAY=").Append(string.Join(",",rule.DaysOfWeek.Distinct().Select(Day)));
        return b.ToString();
    }

    private static string Day(DayOfWeek day)=>day switch{DayOfWeek.Monday=>"MO",DayOfWeek.Tuesday=>"TU",DayOfWeek.Wednesday=>"WE",DayOfWeek.Thursday=>"TH",DayOfWeek.Friday=>"FR",DayOfWeek.Saturday=>"SA",_=>"SU"};
    private static string Escape(string value)=>value.Replace("\","\\").Replace(";","\;").Replace(",","\,").Replace("
","\n").Replace("
","\n");
}
