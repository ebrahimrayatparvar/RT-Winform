using RT.WinForms.Controls;
using RT.WinForms.Core;
namespace RT.WinForms.Navigation;
public sealed record RTCommand(string Id,string Caption,string Category,Action Execute,Keys Shortcut=Keys.None,Func<bool>? IsEnabled=null,string? Keywords=null,Func<bool>? IsChecked=null,Func<string>? DynamicCaption=null,Func<bool>? IsVisible=null)
{
    public string CurrentCaption=>DynamicCaption?.Invoke()??Caption;
    public bool Enabled=>IsEnabled?.Invoke()!=false;
    public bool Checked=>IsChecked?.Invoke()==true;
    public bool Visible=>IsVisible?.Invoke()!=false;
}
public static class RTCommandPalette
{
    private sealed record Item(RTCommand Command,string Display);
    public static bool Show(IWin32Window? owner,IEnumerable<RTCommand> commands,string? initialQuery=null)
    {
        var all=commands?.ToArray()??throw new ArgumentNullException(nameof(commands));
        if(all.Any(c=>string.IsNullOrWhiteSpace(c.Id)||string.IsNullOrWhiteSpace(c.Caption)||c.Execute is null)||all.Select(c=>c.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=all.Length)throw new ArgumentException("Commands require unique ids, captions and actions.",nameof(commands));
        using var form=new RTForm{Text=RTLocalization.Text("CommandPalette.Title","Command Palette"),Width=620,Height=480,StartPosition=FormStartPosition.CenterParent,KeyPreview=true};
        RTSettings.ApplyTo(form);
        var search=new RTSearchBox{Dock=DockStyle.Top,PlaceholderText=RTLocalization.Text("Common.Search","Search")+"…"};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember=nameof(Item.Display),IntegralHeight=false};
        var hint=new RTLabel{Dock=DockStyle.Bottom,Height=28,TextAlign=ContentAlignment.MiddleLeft,Text="↑↓  Enter  Esc"};
        form.Controls.Add(list);form.Controls.Add(search);form.Controls.Add(hint);
        void Refresh()
        {
            string q=search.Query.Trim();var terms=q.Split(' ',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            var matches=all.Where(c=>c.Visible&&c.Enabled&&terms.All(term=>(c.CurrentCaption+" "+c.Category+" "+c.Keywords+" "+c.Id).Contains(term,StringComparison.CurrentCultureIgnoreCase)))
                .Select(c=>new Item(c,c.CurrentCaption+(c.Shortcut==Keys.None?"":"    "+c.Shortcut))).ToArray();
            list.BeginUpdate();try{list.Items.Clear();list.Items.AddRange(matches.Cast<object>().ToArray());if(list.Items.Count>0)list.SelectedIndex=0;}finally{list.EndUpdate();}
        }
        void Execute(){if(list.SelectedItem is not Item item)return;form.Tag=item.Command;form.DialogResult=DialogResult.OK;form.Close();}
        search.QueryChanged+=(_,_)=>Refresh();list.DoubleClick+=(_,_)=>Execute();form.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){Execute();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Escape){form.DialogResult=DialogResult.Cancel;form.Close();}else if(e.KeyCode==Keys.Down&&list.Items.Count>0){list.SelectedIndex=Math.Min(list.Items.Count-1,Math.Max(0,list.SelectedIndex+1));e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Up&&list.Items.Count>0){list.SelectedIndex=Math.Max(0,list.SelectedIndex-1);e.SuppressKeyPress=true;}};
        search.Query=initialQuery??string.Empty;Refresh();form.Shown+=(_,_)=>search.Focus();
        bool accepted=form.ShowDialog(owner)==DialogResult.OK&&form.Tag is RTCommand;if(accepted)((RTCommand)form.Tag!).Execute();return accepted;
    }
}
public sealed class RTCommandRegistry
{
    private readonly Dictionary<string,RTCommand> commands=new(StringComparer.OrdinalIgnoreCase);
    public IReadOnlyCollection<RTCommand> Commands=>commands.Values.ToArray();
    public event EventHandler? Changed;
    public void Register(RTCommand command){ArgumentNullException.ThrowIfNull(command);if(!commands.TryAdd(command.Id,command))throw new ArgumentException("Duplicate command id.",nameof(command));Changed?.Invoke(this,EventArgs.Empty);}
    public bool Remove(string id){bool removed=commands.Remove(id);if(removed)Changed?.Invoke(this,EventArgs.Empty);return removed;}
    public bool TryGet(string id,out RTCommand command)=>commands.TryGetValue(id,out command!);
    public RTCommand Get(string id)=>commands.TryGetValue(id,out var command)?command:throw new KeyNotFoundException("Unknown command: "+id);
    public bool TryExecute(string id){if(!commands.TryGetValue(id,out var command)||!command.Enabled)return false;command.Execute();return true;}
    public bool TryExecuteShortcut(Keys keys)
    {
        var command=commands.Values.FirstOrDefault(c=>c.Shortcut==keys&&c.Enabled);if(command is null)return false;command.Execute();return true;
    }
}