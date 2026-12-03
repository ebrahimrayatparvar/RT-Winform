using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTPageRequest(int Offset,int Count,IReadOnlyList<RTSort> Sorts,IReadOnlyList<RTFilter> Filters);
public interface IRTPageProvider
{
    Task<int> CountAsync(IReadOnlyList<RTFilter> filters,CancellationToken cancellationToken);
    Task<IReadOnlyList<IReadOnlyDictionary<string,object?>>> ReadAsync(RTPageRequest request,CancellationToken cancellationToken);
}
// Construct and call on the Windows Forms UI thread, after a synchronization context is installed.
public sealed class RTAsyncGridSource:IRTGridSource,IDisposable
{
    private readonly IRTPageProvider provider;
    private readonly SynchronizationContext context;
    private readonly int pageSize,maxPages;
    private readonly Dictionary<int,IReadOnlyList<IReadOnlyDictionary<string,object?>>> pages=new();
    private readonly LinkedList<int> recent=new();
    private readonly HashSet<int> pending=new();
    private CancellationTokenSource generation=new();
    private RTSort[] sorts=Array.Empty<RTSort>();
    private RTFilter[] filters=Array.Empty<RTFilter>();
    private bool disposed;
    public int RowCount{get;private set;}
    public event EventHandler? Changed;
    public event EventHandler<RTExceptionEventArgs>? LoadFailed;
    public RTAsyncGridSource(IRTPageProvider provider,int pageSize=128,int maxPages=32)
    {this.provider=provider??throw new ArgumentNullException(nameof(provider));context=SynchronizationContext.Current??throw new InvalidOperationException("A UI synchronization context is required.");if(pageSize<1||maxPages<1)throw new ArgumentOutOfRangeException();this.pageSize=pageSize;this.maxPages=maxPages;}
    public async Task SetQueryAsync(IEnumerable<RTSort>? order=null,IEnumerable<RTFilter>? conditions=null)
    {
        ObjectDisposedException.ThrowIf(disposed,this);var old=generation;generation=new();old.Cancel();old.Dispose();
        sorts=order?.ToArray()??Array.Empty<RTSort>();filters=conditions?.ToArray()??Array.Empty<RTFilter>();pages.Clear();pending.Clear();recent.Clear();RowCount=0;Changed?.Invoke(this,EventArgs.Empty);
        var token=generation.Token;
        try{int count=await provider.CountAsync(filters,token);if(!token.IsCancellationRequested&&!disposed){RowCount=Math.Max(0,count);Changed?.Invoke(this,EventArgs.Empty);}}
        catch(OperationCanceledException)when(token.IsCancellationRequested){}
        catch(Exception ex){if(!token.IsCancellationRequested&&!disposed)LoadFailed?.Invoke(this,new RTExceptionEventArgs(ex));}
    }
    public object? GetValue(int row,string column)
    {
        if(disposed||row<0||row>=RowCount)return null;int page=row/pageSize;
        if(pages.TryGetValue(page,out var records)){Touch(page);int index=row%pageSize;return index<records.Count&&records[index].TryGetValue(column,out var value)?value:null;}
        if(pending.Add(page))_ = FetchAsync(page,generation.Token,sorts,filters);
        return null;
    }
    private void Touch(int page){recent.Remove(page);recent.AddFirst(page);}
    private async Task FetchAsync(int page,CancellationToken token,RTSort[] order,RTFilter[] conditions)
    {
        try{var data=await provider.ReadAsync(new RTPageRequest(page*pageSize,pageSize,order,conditions),token).ConfigureAwait(false);
            context.Post(_=>{if(disposed||token.IsCancellationRequested)return;pending.Remove(page);pages[page]=data;Touch(page);while(pages.Count>maxPages){int evict=recent.Last!.Value;recent.RemoveLast();pages.Remove(evict);}Changed?.Invoke(this,EventArgs.Empty);},null);}
        catch(Exception ex){context.Post(_=>{if(disposed||token.IsCancellationRequested)return;pending.Remove(page);LoadFailed?.Invoke(this,new RTExceptionEventArgs(ex));},null);}
    }
    public void Dispose(){if(disposed)return;disposed=true;generation.Cancel();generation.Dispose();pages.Clear();pending.Clear();recent.Clear();}
}