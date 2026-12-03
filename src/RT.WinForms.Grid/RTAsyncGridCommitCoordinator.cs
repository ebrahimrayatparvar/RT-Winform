namespace RT.WinForms.Grid;

public enum RTGridCommitState{None,Pending,Saving,Saved,Error,Conflict}
public sealed record RTGridCommitResult(bool Success,bool Conflict=false,string? Error=null,IReadOnlyDictionary<string,object?>? ServerValues=null)
{
    public static RTGridCommitResult Ok()=>new(true);
    public static RTGridCommitResult Failed(string error)=>new(false,false,error);
    public static RTGridCommitResult ConcurrencyConflict(string? error=null,IReadOnlyDictionary<string,object?>? serverValues=null)=>new(false,true,error??"The record was changed by another writer.",serverValues);
}
public sealed record RTGridCellCommitStatus(int Row,string Column,RTGridCommitState State,string? Error=null,IReadOnlyDictionary<string,object?>? ServerValues=null);
public sealed class RTGridCommitStatusEventArgs:EventArgs
{
    public RTGridCellCommitStatus Status{get;}public RTGridCommitStatusEventArgs(RTGridCellCommitStatus status)=>Status=status;
}

public sealed class RTAsyncGridCommitCoordinator:IDisposable
{
    private readonly RTTransactionalGridSource source;
    private readonly Func<RTGridEdit,CancellationToken,Task<RTGridCommitResult>> commit;
    private readonly SemaphoreSlim concurrency;
    private readonly SynchronizationContext? context;
    private readonly Dictionary<(int Row,string Column),RTGridCellCommitStatus> states=new();
    private readonly Dictionary<(int Row,string Column),long> generations=new();
    private readonly CancellationTokenSource lifetime=new();
    private bool disposed;

    public bool AutoCommit{get;set;}=true;
    public IReadOnlyCollection<RTGridCellCommitStatus> Statuses=>states.Values.ToArray();
    public event EventHandler<RTGridCommitStatusEventArgs>? StatusChanged;

    public RTAsyncGridCommitCoordinator(RTTransactionalGridSource source,Func<RTGridEdit,CancellationToken,Task<RTGridCommitResult>> commit,int maxParallelCommits=4)
    {
        this.source=source??throw new ArgumentNullException(nameof(source));this.commit=commit??throw new ArgumentNullException(nameof(commit));
        if(maxParallelCommits<1||maxParallelCommits>64)throw new ArgumentOutOfRangeException(nameof(maxParallelCommits));
        concurrency=new SemaphoreSlim(maxParallelCommits,maxParallelCommits);context=SynchronizationContext.Current;source.Changed+=SourceChanged;
    }

    public RTGridCellCommitStatus GetStatus(int row,string column)=>states.TryGetValue((row,column),out var value)?value:new(row,column,RTGridCommitState.None);
    private void SourceChanged(object? sender,RTGridEditEventArgs e)
    {
        if(disposed)return;var key=(e.Edit.Row,e.Edit.Column);long generation=generations.GetValueOrDefault(key)+1;generations[key]=generation;SetStatus(new(e.Edit.Row,e.Edit.Column,RTGridCommitState.Pending));
        if(AutoCommit)_=CommitAsync(e.Edit,generation,lifetime.Token);
    }

    public async Task CommitPendingAsync(CancellationToken cancellationToken=default)
    {
        ObjectDisposedException.ThrowIf(disposed,this);
        using var linked=CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token,cancellationToken);
        var latest=source.PendingChanges.GroupBy(x=>(x.Row,x.Column)).Select(g=>g.Last()).ToArray();
        await Task.WhenAll(latest.Select(edit=>{
            var key=(edit.Row,edit.Column);long generation=generations.GetValueOrDefault(key)+1;generations[key]=generation;return CommitAsync(edit,generation,linked.Token);
        })).ConfigureAwait(false);
    }

    public void Retry(int row,string column)
    {
        ObjectDisposedException.ThrowIf(disposed,this);
        var edit=source.PendingChanges.LastOrDefault(x=>x.Row==row&&x.Column==column);if(edit is null)return;
        var key=(row,column);long generation=generations.GetValueOrDefault(key)+1;generations[key]=generation;_ = CommitAsync(edit,generation,lifetime.Token);
    }

    private async Task CommitAsync(RTGridEdit edit,long generation,CancellationToken token)
    {
        var key=(edit.Row,edit.Column);Post(()=>SetStatus(new(edit.Row,edit.Column,RTGridCommitState.Saving)));
        try
        {
            await concurrency.WaitAsync(token).ConfigureAwait(false);
            RTGridCommitResult result;
            try{result=await commit(edit,token).ConfigureAwait(false);}
            finally{concurrency.Release();}
            if(token.IsCancellationRequested)return;
            Post(()=>{
                if(disposed||generations.GetValueOrDefault(key)!=generation)return;
                if(result.Success)
                {
                    source.AcceptCell(edit.Row,edit.Column,edit.NewValue);
                    SetStatus(new(edit.Row,edit.Column,RTGridCommitState.Saved));
                }
                else SetStatus(new(edit.Row,edit.Column,result.Conflict?RTGridCommitState.Conflict:RTGridCommitState.Error,result.Error,result.ServerValues));
            });
        }
        catch(OperationCanceledException)when(token.IsCancellationRequested){}
        catch(Exception ex)
        {
            Post(()=>{if(!disposed&&generations.GetValueOrDefault(key)==generation)SetStatus(new(edit.Row,edit.Column,RTGridCommitState.Error,ex.Message));});
        }
    }

    private void Post(Action action){if(context is null)action();else context.Post(_=>action(),null);}
    private void SetStatus(RTGridCellCommitStatus value){states[(value.Row,value.Column)]=value;StatusChanged?.Invoke(this,new(value));}

    public void ClearCompleted()
    {
        foreach(var key in states.Where(x=>x.Value.State==RTGridCommitState.Saved).Select(x=>x.Key).ToArray())states.Remove(key);
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;source.Changed-=SourceChanged;lifetime.Cancel();lifetime.Dispose();concurrency.Dispose();states.Clear();
    }
}