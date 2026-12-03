using RT.WinForms.Core;
using System.ComponentModel;

namespace RT.WinForms.Grid;

public class RTServerGridControl:RTGridControl
{
    private RTAsyncGridSource? asyncSource;
    private RTGridColumn[] columns=Array.Empty<RTGridColumn>();
    private bool loading;

    [Browsable(false)]public bool Loading{get=>loading;private set{if(loading==value)return;loading=value;UseWaitCursor=value;LoadingChanged?.Invoke(this,EventArgs.Empty);}}
    [Browsable(false)]public RTAsyncGridSource? AsyncSource=>asyncSource;

    public event EventHandler? LoadingChanged;
    public event EventHandler<RTExceptionEventArgs>? QueryFailed;

    public async Task BindProviderAsync(IRTPageProvider provider,IEnumerable<RTGridColumn> definitions,int pageSize=128,int maxPages=32,CancellationToken cancellationToken=default)
    {
        ArgumentNullException.ThrowIfNull(provider);ArgumentNullException.ThrowIfNull(definitions);
        if(InvokeRequired)throw new InvalidOperationException("BindProviderAsync must be called on the UI thread.");
        var specs=definitions.ToArray();if(specs.Length==0)throw new ArgumentException("At least one column is required.",nameof(definitions));
        DetachSource();
        columns=specs;
        var source=new RTAsyncGridSource(provider,pageSize,maxPages);
        asyncSource=source;source.Changed+=SourceChanged;source.LoadFailed+=SourceFailed;
        SetSource(source,columns);
        Loading=true;
        try{await source.SetQueryAsync();cancellationToken.ThrowIfCancellationRequested();}
        finally{Loading=false;RefreshRows();}
    }

    public async Task ApplyQueryAsync(IEnumerable<RTSort>? sorts=null,IEnumerable<RTFilter>? filters=null,CancellationToken cancellationToken=default)
    {
        if(asyncSource is null)throw new InvalidOperationException("Bind a page provider first.");
        Loading=true;
        try{await asyncSource.SetQueryAsync(sorts,filters);cancellationToken.ThrowIfCancellationRequested();}
        finally{Loading=false;RefreshRows();}
    }

    private void SourceChanged(object? sender,EventArgs e)
    {
        if(IsDisposed)return;
        if(InvokeRequired){BeginInvoke((Action)RefreshRows);return;}
        RefreshRows();
    }

    private void SourceFailed(object? sender,RTExceptionEventArgs error)
    {
        if(IsDisposed)return;
        if(InvokeRequired){BeginInvoke((Action)(()=>SourceFailed(sender,error)));return;}
        Loading=false;QueryFailed?.Invoke(this,error);
    }

    private void DetachSource()
    {
        if(asyncSource is null)return;
        asyncSource.Changed-=SourceChanged;asyncSource.LoadFailed-=SourceFailed;asyncSource.Dispose();asyncSource=null;
    }

    protected override void Dispose(bool disposing){if(disposing)DetachSource();base.Dispose(disposing);}
}
