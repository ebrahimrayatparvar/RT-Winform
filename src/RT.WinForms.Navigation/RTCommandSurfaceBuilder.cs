namespace RT.WinForms.Navigation;

public enum RTCommandSurfaceNodeKind { Command, Menu, Separator }

public sealed record RTCommandSurfaceNode(
    RTCommandSurfaceNodeKind Kind,
    string? CommandId=null,
    string? Text=null,
    IReadOnlyList<RTCommandSurfaceNode>? Children=null,
    bool UseCommandText=true)
{
    public static RTCommandSurfaceNode Command(string commandId,string? text=null)
        =>new(RTCommandSurfaceNodeKind.Command,commandId,text,null,text is null);
    public static RTCommandSurfaceNode Menu(string text,params RTCommandSurfaceNode[] children)
        =>new(RTCommandSurfaceNodeKind.Menu,null,text,children);
    public static RTCommandSurfaceNode Separator()=>new(RTCommandSurfaceNodeKind.Separator);
}

/// <summary>Builds MenuStrip, ContextMenuStrip and ToolStrip surfaces from one command registry.</summary>
public static class RTCommandSurfaceBuilder
{
    public static void Build(RTMenuStrip menu,RTCommandRegistry registry,RTCommandBindingManager bindings,IEnumerable<RTCommandSurfaceNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(menu);menu.Items.Clear();AddMenuItems(menu.Items,registry,bindings,Validate(nodes));
    }

    public static void Build(RTContextMenu menu,RTCommandRegistry registry,RTCommandBindingManager bindings,IEnumerable<RTCommandSurfaceNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(menu);menu.Items.Clear();AddMenuItems(menu.Items,registry,bindings,Validate(nodes));
    }

    public static void Build(RTToolBar toolbar,RTCommandRegistry registry,RTCommandBindingManager bindings,IEnumerable<RTCommandSurfaceNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(toolbar);ArgumentNullException.ThrowIfNull(registry);ArgumentNullException.ThrowIfNull(bindings);
        toolbar.Items.Clear();
        foreach(var node in Validate(nodes))
        {
            switch(node.Kind)
            {
                case RTCommandSurfaceNodeKind.Separator:toolbar.Items.Add(new ToolStripSeparator());break;
                case RTCommandSurfaceNodeKind.Command:
                {
                    var item=new ToolStripButton();if(node.Text is not null)item.Text=node.Text;
                    bindings.Bind(item,registry,node.CommandId!,node.UseCommandText);toolbar.Items.Add(item);break;
                }
                case RTCommandSurfaceNodeKind.Menu:
                {
                    var drop=new ToolStripDropDownButton(node.Text??string.Empty);AddMenuItems(drop.DropDownItems,registry,bindings,node.Children??Array.Empty<RTCommandSurfaceNode>());toolbar.Items.Add(drop);break;
                }
            }
        }
    }

    private static void AddMenuItems(ToolStripItemCollection target,RTCommandRegistry registry,RTCommandBindingManager bindings,IEnumerable<RTCommandSurfaceNode> nodes)
    {
        foreach(var node in nodes)
        {
            switch(node.Kind)
            {
                case RTCommandSurfaceNodeKind.Separator:target.Add(new ToolStripSeparator());break;
                case RTCommandSurfaceNodeKind.Command:
                {
                    var item=new ToolStripMenuItem();if(node.Text is not null)item.Text=node.Text;
                    bindings.Bind(item,registry,node.CommandId!,node.UseCommandText);target.Add(item);break;
                }
                case RTCommandSurfaceNodeKind.Menu:
                {
                    var item=new ToolStripMenuItem(node.Text??string.Empty);AddMenuItems(item.DropDownItems,registry,bindings,node.Children??Array.Empty<RTCommandSurfaceNode>());target.Add(item);break;
                }
            }
        }
    }

    private static RTCommandSurfaceNode[] Validate(IEnumerable<RTCommandSurfaceNode> nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);var result=nodes.ToArray();
        foreach(var node in result)ValidateNode(node);return result;
    }

    private static void ValidateNode(RTCommandSurfaceNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        switch(node.Kind)
        {
            case RTCommandSurfaceNodeKind.Command:
                if(string.IsNullOrWhiteSpace(node.CommandId))throw new ArgumentException("Command surface command nodes require a command id.");
                if(node.Children is {Count:>0})throw new ArgumentException("Command nodes cannot contain children.");
                break;
            case RTCommandSurfaceNodeKind.Menu:
                if(string.IsNullOrWhiteSpace(node.Text))throw new ArgumentException("Command surface menus require text.");
                foreach(var child in node.Children??Array.Empty<RTCommandSurfaceNode>())ValidateNode(child);
                break;
            case RTCommandSurfaceNodeKind.Separator:
                if(node.CommandId is not null||node.Children is {Count:>0})throw new ArgumentException("Separator nodes cannot contain command data.");
                break;
            default:throw new ArgumentOutOfRangeException(nameof(node.Kind));
        }
    }
}
