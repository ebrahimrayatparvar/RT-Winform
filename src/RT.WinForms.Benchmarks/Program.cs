using System.Diagnostics;
using RT.WinForms.Grid;
using RT.WinForms.Export;
using System.Runtime.InteropServices;
using System.Text.Json;
internal static class Program
{
    private sealed record Row(int Id,string Category,decimal Total,DateTime Date);
    private sealed record Sample(string Operation,int Rows,double MedianMs,double P95Ms,long MedianAllocatedBytes);
    private static Sample Measure(string name,int count,Action operation)
    {
        operation();var times=new double[7];var allocations=new long[7];
        for(int i=0;i<times.Length;i++){long before=GC.GetAllocatedBytesForCurrentThread();long start=Stopwatch.GetTimestamp();operation();times[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;allocations[i]=GC.GetAllocatedBytesForCurrentThread()-before;}
        Array.Sort(times);Array.Sort(allocations);return new Sample(name,count,times[3],times[(int)Math.Ceiling(times.Length*.95)-1],allocations[3]);
    }
    private static void Main(string[] args)
    {
        int[] counts=args.Length==0?new[]{10000,100000,1000000}:args.Select(int.Parse).ToArray();
        if(counts.Any(n=>n<1||n>1000000))throw new ArgumentOutOfRangeException(nameof(args));
        var samples=new List<Sample>();
        foreach(int count in counts)
        {
            var data=Enumerable.Range(0,count).Select(i=>new Row(i,"Category "+(i%20),i%1000+0.25m,new DateTime(2026,1,1).AddDays(i%365))).ToArray();
            var selectors=new Dictionary<string,Func<Row,object?>>{{"Id",x=>x.Id},{"Category",x=>x.Category},{"Total",x=>x.Total},{"Date",x=>x.Date}};
            var source=new RTMemoryGridSource<Row>(data,selectors);
            samples.Add(Measure("filter-sort",count,()=>source.ApplyQuery(x=>x.Total>=500,(x,y)=>y.Total.CompareTo(x.Total))));
            samples.Add(Measure("summary",source.RowCount,()=>source.Summarize("Total",RTSummaryKind.Sum)));
            samples.Add(Measure("group-count",source.RowCount,()=>source.GroupCounts("Category")));
            if(count<=100000){var cols=new[]{new RTGridColumn("Id","ID",typeof(int)),new RTGridColumn("Total","Total",typeof(decimal))};samples.Add(Measure("xlsx",source.RowCount,()=>{using var ms=new MemoryStream();RTGridExporter.WriteXlsx(ms,source,cols);}));}
        }
        Console.WriteLine(JsonSerializer.Serialize(new{OS=RuntimeInformation.OSDescription,Framework=RuntimeInformation.FrameworkDescription,Architecture=RuntimeInformation.ProcessArchitecture.ToString(),CPU=Environment.ProcessorCount,Samples=samples},new JsonSerializerOptions{WriteIndented=true}));
    }
}