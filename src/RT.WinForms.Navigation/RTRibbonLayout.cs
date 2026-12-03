using System.Text.Json;
using RT.WinForms.Controls;
namespace RT.WinForms.Navigation;

public sealed record RTRibbonCommandItem(string CommandId,string? Caption=null);
public sealed record RTRibbonGroupLayout(string Caption,IReadOnlyList<RTRibbonCommandItem> Commands);
public sealed record RTRibbonPageLayout(string Caption,IReadOnlyList<RTRibbonGroupLayout> Groups);
public sealed record RTRibbonLayout(IReadOnlyList<RTRibbonPageLayout> Pages,IReadOnlySet<string>? HiddenCommands=null,bool Collapsed=false);

public static class RTRibbonComposer
{
    public static void Apply(RTRibbonControl ribbon,RTCommandRegistry registry,RTRibbonLayout layout)
    {
        ArgumentNullException.ThrowIfNull(ribbon);ArgumentNullException.ThrowIfNull(registry);ArgumentNullException.ThrowIfNull(layout);
        ribbon.ClearPages();var hidden=layout.HiddenCommands??new HashSet<string>();
        foreach(var pageDef in layout.Pages)
        {
            var page=ribbon.AddPage(pageDef.Caption);
            foreach(var groupDef in pageDef.Groups)
            {
                var group=ribbon.AddGroup(page,groupDef.Caption);
                foreach(var item in groupDef.Commands)
                {
                    if(hidden.Contains(item.CommandId))continue;
                    var command=registry.Commands.FirstOrDefault(c=>c.Id.Equals(item.CommandId,StringComparison.OrdinalIgnoreCase));
                    if(command is null)continue;
                    var button=ribbon.AddCommand(group,item.Caption??command.Caption,command.Execute,command.Shortcut);
                    button.Enabled=command.IsEnabled?.Invoke()!=false;
                }
            }
        }
        ribbon.Collapsed=layout.Collapsed;
    }

    public static string Serialize(RTRibbonLayout layout)=>JsonSerializer.Serialize(layout,new JsonSerializerOptions{WriteIndented=true});
    public static RTRibbonLayout Deserialize(string json)=>JsonSerializer.Deserialize<RTRibbonLayout>(json)??throw new ArgumentException("Invalid ribbon layout.",nameof(json));
    public static void Save(string path,RTRibbonLayout layout){string full=Path.GetFullPath(path);Directory.CreateDirectory(Path.GetDirectoryName(full)!);File.WriteAllText(full,Serialize(layout));}
    public static RTRibbonLayout Load(string path)=>Deserialize(File.ReadAllText(path));
}

public static class RTRibbonCustomizeDialog
{
    private sealed record Item(RTCommand Command,string Caption);
    public static bool Show(IWin32Window? owner,RTCommandRegistry registry,RTRibbonLayout layout,out RTRibbonLayout result)
    {
        ArgumentNullException.ThrowIfNull(registry);ArgumentNullException.ThrowIfNull(layout);result=layout;
        using var form=new RTForm{Text="Customize Ribbon",Width=500,Height=560,StartPosition=FormStartPosition.CenterParent};
        var search=new RTSearchBox{Dock=DockStyle.Top,PlaceholderText="Search commands…"};
        var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,DisplayMember=nameof(Item.Caption)};
        var collapsed=new RTCheckBox{Dock=DockStyle.Bottom,Height=30,Text="Start collapsed",Checked=layout.Collapsed};
        var apply=new RTButton{Dock=DockStyle.Bottom,Text="Apply",DialogResult=DialogResult.OK};
        var hidden=layout.HiddenCommands?.ToHashSet(StringComparer.OrdinalIgnoreCase)??new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Refresh()
        {
            string q=search.Query.Trim();var selected=list.CheckedItems.Cast<Item>().Select(x=>x.Command.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach(var c in registry.Commands)if(!hidden.Contains(c.Id))selected.Add(c.Id);
            list.BeginUpdate();try{list.Items.Clear();foreach(var c in registry.Commands.Where(c=>q.Length==0||(c.Caption+" "+c.Category+" "+c.Keywords).Contains(q,StringComparison.CurrentCultureIgnoreCase)).OrderBy(c=>c.Category).ThenBy(c=>c.Caption)){var item=new Item(c,c.Category+" / "+c.Caption);int i=list.Items.Add(item);list.SetItemChecked(i,selected.Contains(c.Id));}}finally{list.EndUpdate();}
        }
        search.QueryChanged+=(_,_)=>Refresh();form.Controls.Add(list);form.Controls.Add(search);form.Controls.Add(collapsed);form.Controls.Add(apply);form.AcceptButton=apply;Refresh();
        if(form.ShowDialog(owner)!=DialogResult.OK)return false;
        var visible=list.CheckedItems.Cast<Item>().Select(x=>x.Command.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var all=registry.Commands.Select(x=>x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);all.ExceptWith(visible);
        result=layout with{HiddenCommands=all,Collapsed=collapsed.Checked};return true;
    }
}