using System.Text.Json;
namespace RT.WinForms.Grid;
public sealed record RTColumnLayout(string Key,int Width,int DisplayIndex,bool Visible,bool Frozen);
public static class RTGridLayout
{
    public static string Capture(RTGridControl grid)=>JsonSerializer.Serialize(grid.Columns.Cast<DataGridViewColumn>().Select(c=>new RTColumnLayout(c.Name,c.Width,c.DisplayIndex,c.Visible,c.Frozen)));
    public static void Restore(RTGridControl grid,string json)
    {
        var specs=JsonSerializer.Deserialize<RTColumnLayout[]>(json)??throw new ArgumentException("Invalid layout.",nameof(json));
        if(specs.Any(s=>s.Width<5||s.Width>65536||s.DisplayIndex<0)||specs.Select(s=>s.Key).Distinct().Count()!=specs.Length)throw new ArgumentException("Invalid column layout.",nameof(json));
        var columns=grid.Columns.Cast<DataGridViewColumn>().ToArray();var known=specs.Where(s=>columns.Any(c=>c.Name==s.Key)).OrderBy(s=>s.DisplayIndex).ToArray();
        grid.SuspendLayout();
        try{foreach(var c in columns)c.Frozen=false;int index=0;foreach(var s in known){var c=grid.Columns[s.Key]!;c.DisplayIndex=index++;c.Width=s.Width;c.Visible=s.Visible;}foreach(var s in known.Where(s=>s.Frozen))grid.Columns[s.Key]!.Frozen=true;}
        finally{grid.ResumeLayout();}
    }
    public static void Save(RTGridControl grid,string path){var full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,Capture(grid));}
    public static bool TryLoad(RTGridControl grid,string path)
    {
        if(!File.Exists(path))return false;
        try{Restore(grid,File.ReadAllText(path));return true;}catch(Exception ex)when(ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException){return false;}
    }
}
