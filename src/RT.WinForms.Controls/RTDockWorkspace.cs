using System.ComponentModel;
using System.Text.Json;
namespace RT.WinForms.Controls;

public sealed record RTDockPaneState(string Key,DockStyle Region,bool Visible,bool Floating,Rectangle FloatingBounds);
public sealed record RTDockLayout(IReadOnlyList<RTDockPaneState> Panes);

public class RTDockWorkspace:UserControl
{
    private sealed class Pane
    {
        public required string Key;
        public required string Title;
        public required DockStyle DefaultRegion;
        public required Func<Control> Factory;
        public Control? Content;
        public Form? FloatingForm;
    }

    private readonly RTDockPanel dock=new(){Dock=DockStyle.Fill};
    private readonly Dictionary<string,Pane> panes=new(StringComparer.OrdinalIgnoreCase);
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTDockPanel DockSurface=>dock;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<string> PaneKeys=>panes.Keys.ToArray();
    public event EventHandler? LayoutChanged;

    public RTDockWorkspace()=>Controls.Add(dock);

    public void RegisterPane(string key,string title,DockStyle defaultRegion,Func<Control> factory)
    {
        if(string.IsNullOrWhiteSpace(key))throw new ArgumentException("Pane key is required.",nameof(key));
        if(defaultRegion==DockStyle.None)throw new ArgumentException("A dock region is required.",nameof(defaultRegion));
        ArgumentNullException.ThrowIfNull(factory);
        if(!panes.TryAdd(key,new Pane{Key=key,Title=title,DefaultRegion=defaultRegion,Factory=factory}))throw new ArgumentException("Duplicate pane key.",nameof(key));
    }

    public Control ShowPane(string key,DockStyle? region=null)
    {
        var pane=Get(key);var content=EnsureContent(pane);
        if(pane.FloatingForm is not null&&!pane.FloatingForm.IsDisposed){pane.FloatingForm.Close();pane.FloatingForm=null;}
        dock.DockContent(content,region??pane.DefaultRegion);content.Visible=true;LayoutChanged?.Invoke(this,EventArgs.Empty);return content;
    }

    public bool HidePane(string key)
    {
        var pane=Get(key);if(pane.Content is null)return false;
        if(pane.FloatingForm is not null&&!pane.FloatingForm.IsDisposed){pane.FloatingForm.Close();pane.FloatingForm=null;}
        pane.Content.Visible=false;LayoutChanged?.Invoke(this,EventArgs.Empty);return true;
    }

    public Form FloatPane(string key,Rectangle? bounds=null,IWin32Window? owner=null)
    {
        var pane=Get(key);var content=EnsureContent(pane);
        if(pane.FloatingForm is not null&&!pane.FloatingForm.IsDisposed){pane.FloatingForm.Activate();return pane.FloatingForm;}
        var form=dock.Float(content,pane.Title,bounds?.Size);
        pane.FloatingForm=form;
        if(bounds is Rectangle b){form.StartPosition=FormStartPosition.Manual;form.Bounds=ConstrainToScreen(b);}
        form.FormClosed+=(_,_)=>{pane.FloatingForm=null;LayoutChanged?.Invoke(this,EventArgs.Empty);};
        form.Show(owner??FindForm());LayoutChanged?.Invoke(this,EventArgs.Empty);return form;
    }

    public string CaptureLayout()
    {
        var states=panes.Values.Select(p=>{
            bool floating=p.FloatingForm is {IsDisposed:false};
            Rectangle bounds=floating?p.FloatingForm!.Bounds:Rectangle.Empty;
            bool visible=floating||(p.Content?.Visible??false);
            DockStyle region=p.Content?.Parent is Control parent&&parent.Parent==dock?parent.Dock:p.DefaultRegion;
            return new RTDockPaneState(p.Key,region,visible,floating,bounds);
        }).ToArray();
        return JsonSerializer.Serialize(new RTDockLayout(states),new JsonSerializerOptions{WriteIndented=true});
    }

    public void RestoreLayout(string json,IWin32Window? owner=null)
    {
        var layout=JsonSerializer.Deserialize<RTDockLayout>(json)??throw new ArgumentException("Invalid dock layout.",nameof(json));
        foreach(var state in layout.Panes)
        {
            if(!panes.ContainsKey(state.Key))continue;
            if(!state.Visible){HidePane(state.Key);continue;}
            if(state.Floating)FloatPane(state.Key,state.FloatingBounds.IsEmpty?null:state.FloatingBounds,owner);
            else ShowPane(state.Key,state.Region==DockStyle.None?null:state.Region);
        }
        LayoutChanged?.Invoke(this,EventArgs.Empty);
    }

    public void SaveLayout(string path){string full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,CaptureLayout());}
    public void LoadLayout(string path,IWin32Window? owner=null)=>RestoreLayout(File.ReadAllText(path),owner);

    private Pane Get(string key)=>panes.TryGetValue(key,out var pane)?pane:throw new KeyNotFoundException("Unknown dock pane: "+key);
    private Control EnsureContent(Pane pane){if(pane.Content is null||pane.Content.IsDisposed){pane.Content=pane.Factory()??throw new InvalidOperationException("Pane factory returned null.");pane.Content.Name="dockPane_"+pane.Key;}return pane.Content;}
    private static Rectangle ConstrainToScreen(Rectangle bounds)
    {
        var area=Screen.FromRectangle(bounds).WorkingArea;int w=Math.Clamp(bounds.Width,180,area.Width),h=Math.Clamp(bounds.Height,120,area.Height);
        int x=Math.Clamp(bounds.X,area.Left,area.Right-w),y=Math.Clamp(bounds.Y,area.Top,area.Bottom-h);return new(x,y,w,h);
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing)foreach(var pane in panes.Values){if(pane.FloatingForm is {IsDisposed:false})pane.FloatingForm.Close();pane.Content?.Dispose();}
        base.Dispose(disposing);
    }
}