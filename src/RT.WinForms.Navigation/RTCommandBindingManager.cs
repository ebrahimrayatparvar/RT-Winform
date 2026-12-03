using RT.WinForms.Controls;

namespace RT.WinForms.Navigation;

public sealed class RTCommandBindingManager:IDisposable
{
    private readonly List<Action> refreshers=new();
    private readonly List<Action> detach=new();
    private bool disposed;
    private bool autoRefresh=true;

    public bool AutoRefreshOnIdle
    {
        get=>autoRefresh;
        set
        {
            ThrowIfDisposed();if(autoRefresh==value)return;autoRefresh=value;
            if(value)Application.Idle+=OnIdle;else Application.Idle-=OnIdle;
        }
    }

    public RTCommandBindingManager()=>Application.Idle+=OnIdle;

    public void Bind(ButtonBase button,RTCommand command,bool useCommandText=true)
    {
        ThrowIfDisposed();ArgumentNullException.ThrowIfNull(button);ArgumentNullException.ThrowIfNull(command);
        EventHandler click=(_,_)=>{if(command.Enabled)command.Execute();Refresh();};button.Click+=click;detach.Add(()=>button.Click-=click);
        void Update()
        {
            if(button.IsDisposed)return;button.Enabled=command.Enabled;button.Visible=command.Visible;if(useCommandText)button.Text=command.CurrentCaption;
            if(button is CheckBox check)check.Checked=command.Checked;
        }
        refreshers.Add(Update);Update();
    }

    public void Bind(RTButton button,RTCommand command,bool useCommandText=true)=>Bind((ButtonBase)button,command,useCommandText);

    public void Bind(ToolStripItem item,RTCommand command,bool useCommandText=true)
    {
        ThrowIfDisposed();ArgumentNullException.ThrowIfNull(item);ArgumentNullException.ThrowIfNull(command);
        EventHandler click=(_,_)=>{if(command.Enabled)command.Execute();Refresh();};item.Click+=click;detach.Add(()=>item.Click-=click);
        void Update()
        {
            if(item.IsDisposed)return;item.Enabled=command.Enabled;item.Visible=command.Visible;if(useCommandText)item.Text=command.CurrentCaption;
            if(item is ToolStripMenuItem menu){menu.Checked=command.Checked;menu.ShortcutKeys=command.Shortcut;menu.ShowShortcutKeys=command.Shortcut!=Keys.None;}
            else if(item is ToolStripButton button)button.Checked=command.Checked;
        }
        refreshers.Add(Update);Update();
    }

    public void Bind(ButtonBase button,RTCommandRegistry registry,string commandId,bool useCommandText=true)=>Bind(button,registry.Get(commandId),useCommandText);
    public void Bind(ToolStripItem item,RTCommandRegistry registry,string commandId,bool useCommandText=true)=>Bind(item,registry.Get(commandId),useCommandText);

    public void AttachShortcuts(Form form,RTCommandRegistry registry)
    {
        ThrowIfDisposed();ArgumentNullException.ThrowIfNull(form);ArgumentNullException.ThrowIfNull(registry);form.KeyPreview=true;
        KeyEventHandler handler=(_,e)=>{if(!registry.TryExecuteShortcut(e.KeyData))return;e.Handled=true;e.SuppressKeyPress=true;Refresh();};
        form.KeyDown+=handler;detach.Add(()=>form.KeyDown-=handler);
    }

    public void Refresh()
    {
        if(disposed)return;foreach(var update in refreshers.ToArray())update();
    }

    private void OnIdle(object? sender,EventArgs e)=>Refresh();
    private void ThrowIfDisposed(){ObjectDisposedException.ThrowIf(disposed,this);}

    public void Dispose()
    {
        if(disposed)return;disposed=true;Application.Idle-=OnIdle;
        for(int i=detach.Count-1;i>=0;i--)try{detach[i]();}catch(ObjectDisposedException){}
        detach.Clear();refreshers.Clear();
    }
}
