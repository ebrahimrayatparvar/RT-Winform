namespace RT.WinForms.Grid;

public sealed record RTGridEdit(int Row,string Column,object? OldValue,object? NewValue,DateTime TimestampUtc);
public sealed class RTGridEditEventArgs:EventArgs{public RTGridEdit Edit{get;}public RTGridEditEventArgs(RTGridEdit edit)=>Edit=edit;}

public sealed class RTTransactionalGridSource:IRTEditableGridSource
{
    private readonly IRTEditableGridSource inner;
    private readonly Stack<RTGridEdit> undo=new();
    private readonly Stack<RTGridEdit> redo=new();
    private readonly List<RTGridEdit> pending=new();
    private bool replaying;
    public int HistoryLimit{get;set;}=500;
    public int RowCount=>inner.RowCount;
    public int PendingCount=>pending.Count;
    public bool CanUndo=>undo.Count>0;
    public bool CanRedo=>redo.Count>0;
    public IReadOnlyList<RTGridEdit> PendingChanges=>pending.ToArray();
    public event EventHandler<RTGridEditEventArgs>? Changed;
    public event EventHandler? HistoryChanged;

    public RTTransactionalGridSource(IRTEditableGridSource inner)=>this.inner=inner??throw new ArgumentNullException(nameof(inner));
    public object? GetValue(int row,string column)=>inner.GetValue(row,column);
    public bool CanEdit(string column)=>inner.CanEdit(column);
    public bool TrySetValue(int row,string column,object? value,out string? error)
    {
        object? old=inner.GetValue(row,column);if(Equals(old,value)){error=null;return true;}
        if(!inner.TrySetValue(row,column,value,out error))return false;
        var edit=new RTGridEdit(row,column,old,value,DateTime.UtcNow);
        if(!replaying)
        {
            undo.Push(edit);redo.Clear();pending.Add(edit);Trim();HistoryChanged?.Invoke(this,EventArgs.Empty);
        }
        Changed?.Invoke(this,new(edit));return true;
    }
    public bool Undo(out string? error)
    {
        error=null;if(undo.Count==0)return false;var edit=undo.Pop();replaying=true;
        try
        {
            if(!inner.TrySetValue(edit.Row,edit.Column,edit.OldValue,out error)){undo.Push(edit);return false;}
            redo.Push(edit);RemovePending(edit);Changed?.Invoke(this,new(edit with{NewValue=edit.OldValue,TimestampUtc=DateTime.UtcNow}));HistoryChanged?.Invoke(this,EventArgs.Empty);return true;
        }
        finally{replaying=false;}
    }
    public bool Redo(out string? error)
    {
        error=null;if(redo.Count==0)return false;var edit=redo.Pop();replaying=true;
        try
        {
            if(!inner.TrySetValue(edit.Row,edit.Column,edit.NewValue,out error)){redo.Push(edit);return false;}
            undo.Push(edit);pending.Add(edit with{TimestampUtc=DateTime.UtcNow});Changed?.Invoke(this,new(edit));Trim();HistoryChanged?.Invoke(this,EventArgs.Empty);return true;
        }
        finally{replaying=false;}
    }
    public void AcceptChanges(){pending.Clear();undo.Clear();redo.Clear();HistoryChanged?.Invoke(this,EventArgs.Empty);}
    public bool AcceptCell(int row,string column,object? committedValue)
    {
        if(!Equals(inner.GetValue(row,column),committedValue))return false;
        int removed=pending.RemoveAll(x=>x.Row==row&&x.Column==column);
        if(removed>0)HistoryChanged?.Invoke(this,EventArgs.Empty);
        return removed>0;
    }
    public bool RejectChanges(out string? error)
    {
        error=null;replaying=true;
        try
        {
            for(int i=pending.Count-1;i>=0;i--)
            {
                var edit=pending[i];if(!inner.TrySetValue(edit.Row,edit.Column,edit.OldValue,out error))return false;
                Changed?.Invoke(this,new(edit with{NewValue=edit.OldValue,TimestampUtc=DateTime.UtcNow}));
            }
            pending.Clear();undo.Clear();redo.Clear();HistoryChanged?.Invoke(this,EventArgs.Empty);return true;
        }
        finally{replaying=false;}
    }
    private void RemovePending(RTGridEdit edit)
    {
        int index=pending.FindLastIndex(x=>x.Row==edit.Row&&x.Column==edit.Column&&Equals(x.NewValue,edit.NewValue));if(index>=0)pending.RemoveAt(index);
    }
    private void Trim()
    {
        int limit=Math.Max(1,HistoryLimit);if(undo.Count<=limit)return;var keep=undo.Take(limit).Reverse().ToArray();undo.Clear();foreach(var item in keep)undo.Push(item);
    }
}