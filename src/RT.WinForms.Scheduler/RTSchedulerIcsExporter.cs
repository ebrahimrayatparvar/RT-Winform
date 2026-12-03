using System.Text;

namespace RT.WinForms.Scheduler;

public static class RTSchedulerIcsExporter
{
    public static void Write(Stream output,IEnumerable<RTSchedulerAppointment> appointments,string productId="-//RT WinForms//Scheduler//EN")
    {
        ArgumentNullException.ThrowIfNull(output);ArgumentNullException.ThrowIfNull(appointments);if(!output.CanWrite)throw new ArgumentException("Output stream must be writable.",nameof(output));
        using var writer=new StreamWriter(output,new UTF8Encoding(false),1024,true){NewLine="\r\n"};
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

    public static IReadOnlyList<RTSchedulerAppointment> Read(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);if(!input.CanRead)throw new ArgumentException("Input stream must be readable.",nameof(input));
        using var reader=new StreamReader(input,Encoding.UTF8,true,1024,true);var physical=new List<string>();string? line;while((line=reader.ReadLine()) is not null)physical.Add(line);
        var lines=new List<string>();foreach(var current in physical){if((current.StartsWith(' ')||current.StartsWith('\t'))&&lines.Count>0)lines[^1]+=current[1..];else lines.Add(current);}
        var result=new List<RTSchedulerAppointment>();Dictionary<string,string>? fields=null;
        foreach(var current in lines)
        {
            if(current.Equals("BEGIN:VEVENT",StringComparison.OrdinalIgnoreCase)){fields=new(StringComparer.OrdinalIgnoreCase);continue;}
            if(current.Equals("END:VEVENT",StringComparison.OrdinalIgnoreCase))
            {
                if(fields is not null&&TryAppointment(fields,out var item))result.Add(item);fields=null;continue;
            }
            if(fields is null)continue;int colon=current.IndexOf(':');if(colon<=0)continue;string key=current[..colon];int semi=key.IndexOf(';');if(semi>=0)key=key[..semi];fields[key]=current[(colon+1)..];
        }
        return result;
    }

    public static IReadOnlyList<RTSchedulerAppointment> Read(string path){using var stream=File.OpenRead(path);return Read(stream);}

    private static bool TryAppointment(IReadOnlyDictionary<string,string> fields,out RTSchedulerAppointment item)
    {
        item=null!;if(!fields.TryGetValue("DTSTART",out var startText)||!fields.TryGetValue("DTEND",out var endText)||!ParseDate(startText,out var start)||!ParseDate(endText,out var end)||end<=start)return false;
        string title=fields.TryGetValue("SUMMARY",out var summary)?Unescape(summary):"Appointment";
        string? location=fields.TryGetValue("LOCATION",out var loc)?Unescape(loc):null;string? resource=fields.TryGetValue("X-RT-RESOURCE",out var res)?Unescape(res):null;
        Guid id=Guid.NewGuid();if(fields.TryGetValue("UID",out var uid)){string raw=uid.Split('@')[0];Guid.TryParse(raw,out id);if(id==Guid.Empty)id=Guid.NewGuid();}
        RTRecurrenceRule? recurrence=fields.TryGetValue("RRULE",out var rule)?ParseRule(rule):null;
        item=new(id,title,start,end,null,location,null,recurrence,resource);return true;
    }

    private static bool ParseDate(string text,out DateTime value)
    {
        string[] formats={"yyyyMMdd'T'HHmmss'Z'","yyyyMMdd'T'HHmmss","yyyyMMdd"};
        if(DateTime.TryParseExact(text,formats,System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AssumeUniversal|System.Globalization.DateTimeStyles.AdjustToUniversal,out value))
        {if(!text.EndsWith("Z",StringComparison.OrdinalIgnoreCase))value=DateTime.SpecifyKind(value,DateTimeKind.Unspecified);return true;}
        return false;
    }

    private static RTRecurrenceRule? ParseRule(string text)
    {
        var parts=text.Split(';',StringSplitOptions.RemoveEmptyEntries).Select(x=>x.Split('=',2)).Where(x=>x.Length==2).ToDictionary(x=>x[0],x=>x[1],StringComparer.OrdinalIgnoreCase);
        if(!parts.TryGetValue("FREQ",out var freqText)||!Enum.TryParse<RTRecurrenceFrequency>(freqText,true,out var frequency)||frequency==RTRecurrenceFrequency.None)return null;
        int interval=parts.TryGetValue("INTERVAL",out var iv)&&int.TryParse(iv,out var parsedInterval)?Math.Max(1,parsedInterval):1;
        int? count=parts.TryGetValue("COUNT",out var cv)&&int.TryParse(cv,out var parsedCount)&&parsedCount>0?parsedCount:null;
        DateTime? until=parts.TryGetValue("UNTIL",out var uv)&&ParseDate(uv,out var parsedUntil)?parsedUntil:null;
        IReadOnlyList<DayOfWeek>? days=null;if(parts.TryGetValue("BYDAY",out var byDay)){days=byDay.Split(',',StringSplitOptions.RemoveEmptyEntries).Select(ParseDay).Where(x=>x.HasValue).Select(x=>x!.Value).Distinct().ToArray();}
        return new(frequency,interval,count,until,days);
    }

    private static DayOfWeek? ParseDay(string value)=>value.ToUpperInvariant() switch{"MO"=>DayOfWeek.Monday,"TU"=>DayOfWeek.Tuesday,"WE"=>DayOfWeek.Wednesday,"TH"=>DayOfWeek.Thursday,"FR"=>DayOfWeek.Friday,"SA"=>DayOfWeek.Saturday,"SU"=>DayOfWeek.Sunday,_=>null};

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
    private static string Unescape(string value)
    {
        if(string.IsNullOrEmpty(value))return string.Empty;
        var result=new StringBuilder(value.Length);
        bool escaped=false;
        foreach(char ch in value)
        {
            if(escaped)
            {
                result.Append(ch is 'n' or 'N' ? '\n' : ch);
                escaped=false;
            }
            else if(ch=='\\')
            {
                escaped=true;
            }
            else
            {
                result.Append(ch);
            }
        }
        if(escaped)result.Append('\\');
        return result.ToString();
    }

    private static string Escape(string value)=>value
        .Replace("\\","\\\\",StringComparison.Ordinal)
        .Replace(";","\\;",StringComparison.Ordinal)
        .Replace(",","\\,",StringComparison.Ordinal)
        .Replace("\r\n","\\n",StringComparison.Ordinal)
        .Replace("\r","\\n",StringComparison.Ordinal)
        .Replace("\n","\\n",StringComparison.Ordinal);
}
