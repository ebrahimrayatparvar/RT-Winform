using System.ComponentModel;

namespace RT.WinForms.Controls;

public interface IRTVirtualListSource
{
    int Count{get;}
    string GetText(int index,string column);
    int GetImageIndex(int index)=>-1;
}

public sealed record RTVirtualListColumn(string Key,string Caption,int Width=140,HorizontalAlignment Alignment=HorizontalAlignment.Left);

public class RTVirtualListView:RTListView
{
    private IRTVirtualListSource? source;
    private RTVirtualListColumn[] definitions=Array.Empty<RTVirtualListColumn>();
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IRTVirtualListSource? Source=>source;

    public RTVirtualListView()
    {
        VirtualMode=true;RetrieveVirtualItem+=Retrieve;CacheVirtualItems+=Cache;SearchForVirtualItem+=Search;
    }

    public void SetSource(IRTVirtualListSource value,IEnumerable<RTVirtualListColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(value);ArgumentNullException.ThrowIfNull(columns);
        var specs=columns.ToArray();
        if(specs.Length==0||specs.Any(x=>string.IsNullOrWhiteSpace(x.Key)||x.Width<20)||specs.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=specs.Length)throw new ArgumentException("Invalid virtual list columns.",nameof(columns));
        source=value;definitions=specs;BeginUpdate();
        try
        {
            Columns.Clear();foreach(var c in specs)Columns.Add(c.Caption,c.Width,c.Alignment);
            VirtualListSize=Math.Max(0,value.Count);
        }
        finally{EndUpdate();}
        Invalidate();
    }

    public void RefreshVirtualSize()
    {
        if(source is null)return;VirtualListSize=Math.Max(0,source.Count);Invalidate();
    }

    private void Retrieve(object? sender,RetrieveVirtualItemEventArgs e)
    {
        if(source is null||e.ItemIndex<0||e.ItemIndex>=source.Count){e.Item=new ListViewItem();return;}
        var first=definitions.Length==0?string.Empty:source.GetText(e.ItemIndex,definitions[0].Key);
        var item=new ListViewItem(first){ImageIndex=source.GetImageIndex(e.ItemIndex)};
        for(int i=1;i<definitions.Length;i++)item.SubItems.Add(source.GetText(e.ItemIndex,definitions[i].Key));
        e.Item=item;
    }

    private void Cache(object? sender,CacheVirtualItemsEventArgs e)
    {
        // Source owns caching policy. This event intentionally avoids materializing ListViewItem objects.
    }

    private void Search(object? sender,SearchForVirtualItemEventArgs e)
    {
        if(source is null||definitions.Length==0||string.IsNullOrEmpty(e.Text))return;
        int start=Math.Clamp(e.StartIndex,0,Math.Max(0,source.Count-1));
        for(int offset=0;offset<source.Count;offset++)
        {
            int index=(start+offset)%source.Count;
            if(source.GetText(index,definitions[0].Key).StartsWith(e.Text,StringComparison.CurrentCultureIgnoreCase)){e.Index=index;return;}
        }
        e.Index=-1;
    }
}

public sealed class RTDelegateVirtualListSource:IRTVirtualListSource
{
    private readonly Func<int,string,string> text;
    private readonly Func<int,int>? image;
    public int Count{get;private set;}
    public RTDelegateVirtualListSource(int count,Func<int,string,string> text,Func<int,int>? image=null)
    {
        if(count<0)throw new ArgumentOutOfRangeException(nameof(count));Count=count;this.text=text??throw new ArgumentNullException(nameof(text));this.image=image;
    }
    public string GetText(int index,string column)=>text(index,column)??string.Empty;
    public int GetImageIndex(int index)=>image?.Invoke(index)??-1;
    public void SetCount(int count){if(count<0)throw new ArgumentOutOfRangeException(nameof(count));Count=count;}
}
