using System.Text.Json;
namespace RT.WinForms.Grid;
public sealed record RTNamedGridLayout(string Name,string Layout,DateTime UpdatedUtc);
public sealed class RTGridLayoutStore
{
    private readonly Dictionary<string,RTNamedGridLayout> layouts=new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyCollection<string> Names=>layouts.Keys.OrderBy(x=>x,StringComparer.CurrentCultureIgnoreCase).ToArray();
    public void Capture(string name,RTGridControl grid)
    {
        if(string.IsNullOrWhiteSpace(name))throw new ArgumentException("Layout name is required.",nameof(name));ArgumentNullException.ThrowIfNull(grid);
        layouts[name]=new(name,RTGridLayout.Capture(grid),DateTime.UtcNow);
    }
    public bool Restore(string name,RTGridControl grid){ArgumentNullException.ThrowIfNull(grid);if(!layouts.TryGetValue(name,out var entry))return false;RTGridLayout.Restore(grid,entry.Layout);return true;}
    public bool Remove(string name)=>layouts.Remove(name);
    public void Clear()=>layouts.Clear();
    public string Serialize()=>JsonSerializer.Serialize(layouts.Values.OrderBy(x=>x.Name).ToArray(),new JsonSerializerOptions{WriteIndented=true});
    public void Deserialize(string json)
    {
        var items=JsonSerializer.Deserialize<RTNamedGridLayout[]>(json)??throw new ArgumentException("Invalid grid layout store.",nameof(json));layouts.Clear();
        foreach(var item in items){if(string.IsNullOrWhiteSpace(item.Name)||!layouts.TryAdd(item.Name,item))throw new ArgumentException("Layout names must be unique and non-empty.",nameof(json));}
    }
    public void Save(string path){string full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,Serialize());}
    public void Load(string path)=>Deserialize(File.ReadAllText(path));
}