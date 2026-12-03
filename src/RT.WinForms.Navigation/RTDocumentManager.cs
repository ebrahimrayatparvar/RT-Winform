using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;
namespace RT.WinForms.Navigation;

public sealed class RTDocumentClosingEventArgs:CancelEventArgs
{
    public string Key{get;}public Control Content{get;}
    public RTDocumentClosingEventArgs(string key,Control content){Key=key;Content=content;}
}
public class RTDocumentManager:UserControl
{
    private sealed record Entry(string Key,TabPage Page,Control Content);
    private readonly RTTabControl tabs=new(){Dock=DockStyle.Fill};
    private readonly Dictionary<string,Entry> entries=new(StringComparer.OrdinalIgnoreCase);
    [DefaultValue(true)]public bool ShowCloseButtons{get;set;}=true;
    [DefaultValue(false)]public bool DisposeContentOnClose{get;set;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? ActiveKey=>tabs.SelectedTab?.Tag as string;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<string> Keys=>entries.Keys.ToArray();
    public event EventHandler<RTDocumentClosingEventArgs>? DocumentClosing;
    public event EventHandler? ActiveDocumentChanged;

    public RTDocumentManager()
    {
        Controls.Add(tabs);tabs.SelectedIndexChanged+=(_,_)=>ActiveDocumentChanged?.Invoke(this,EventArgs.Empty);
        tabs.MouseDown+=TabsMouseDown;
    }

    public Control Open(string key,string title,Func<Control> factory,bool select=true)
    {
        if(string.IsNullOrWhiteSpace(key))throw new ArgumentException("Document key is required.",nameof(key));
        ArgumentNullException.ThrowIfNull(factory);
        if(entries.TryGetValue(key,out var existing)){if(select)tabs.SelectedTab=existing.Page;return existing.Content;}
        var content=factory()??throw new InvalidOperationException("Document factory returned null.");content.Dock=DockStyle.Fill;
        var page=new TabPage(title){Tag=key};page.Controls.Add(content);entries.Add(key,new(key,page,content));tabs.TabPages.Add(page);if(select)tabs.SelectedTab=page;return content;
    }
    public bool Activate(string key){if(!entries.TryGetValue(key,out var entry))return false;tabs.SelectedTab=entry.Page;return true;}
    public bool Rename(string key,string title){if(!entries.TryGetValue(key,out var entry))return false;entry.Page.Text=title;return true;}
    public bool Close(string key)
    {
        if(!entries.TryGetValue(key,out var entry))return false;
        var args=new RTDocumentClosingEventArgs(key,entry.Content);DocumentClosing?.Invoke(this,args);if(args.Cancel)return false;
        entries.Remove(key);tabs.TabPages.Remove(entry.Page);
        if(DisposeContentOnClose)entry.Content.Dispose();else{entry.Content.Parent=null;entry.Page.Dispose();}
        if(!DisposeContentOnClose&&!entry.Page.IsDisposed)entry.Page.Dispose();return true;
    }
    public void CloseAll()
    {
        foreach(var key in entries.Keys.ToArray())if(!Close(key))break;
    }
    private void TabsMouseDown(object? sender,MouseEventArgs e)
    {
        if(!ShowCloseButtons||e.Button!=MouseButtons.Middle)return;
        for(int i=0;i<tabs.TabPages.Count;i++)if(tabs.GetTabRect(i).Contains(e.Location)&&tabs.TabPages[i].Tag is string key){Close(key);break;}
    }
    protected override bool ProcessCmdKey(ref Message msg,System.Windows.Forms.Keys keyData)
    {
        if(keyData==(System.Windows.Forms.Keys.Control|System.Windows.Forms.Keys.W)&&ActiveKey is string key){Close(key);return true;}
        if(keyData==(System.Windows.Forms.Keys.Control|System.Windows.Forms.Keys.Tab)&&tabs.TabCount>1){tabs.SelectedIndex=(tabs.SelectedIndex+1)%tabs.TabCount;return true;}
        if(keyData==(System.Windows.Forms.Keys.Control|System.Windows.Forms.Keys.Shift|System.Windows.Forms.Keys.Tab)&&tabs.TabCount>1){tabs.SelectedIndex=(tabs.SelectedIndex-1+tabs.TabCount)%tabs.TabCount;return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }
}
