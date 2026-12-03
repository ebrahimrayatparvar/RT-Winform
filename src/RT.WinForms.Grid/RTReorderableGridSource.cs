namespace RT.WinForms.Grid;
public interface IRTReorderableGridSource:IRTGridSource
{
    bool CanMove(int from,int to);
    void Move(int from,int to);
}
public sealed class RTReorderableGridSource<T>:IRTReorderableGridSource
{
    private readonly IList<T> rows;
    private readonly IReadOnlyDictionary<string,Func<T,object?>> selectors;
    public RTReorderableGridSource(IList<T> rows,IReadOnlyDictionary<string,Func<T,object?>> selectors){this.rows=rows??throw new ArgumentNullException(nameof(rows));this.selectors=selectors??throw new ArgumentNullException(nameof(selectors));}
    public int RowCount=>rows.Count;
    public object? GetValue(int row,string column)=>selectors[column](rows[row]);
    public bool CanMove(int from,int to)=>from>=0&&from<rows.Count&&to>=0&&to<rows.Count&&from!=to;
    public void Move(int from,int to){if(!CanMove(from,to))return;var item=rows[from];rows.RemoveAt(from);if(to>from)to--;rows.Insert(to,item);}
}
public sealed class RTRowDragDropBehavior:IDisposable
{
    private readonly RTGridControl grid;
    private readonly IRTReorderableGridSource source;
    private int sourceRow=-1;
    public event EventHandler? RowsReordered;
    public RTRowDragDropBehavior(RTGridControl grid,IRTReorderableGridSource source)
    {
        this.grid=grid??throw new ArgumentNullException(nameof(grid));this.source=source??throw new ArgumentNullException(nameof(source));
        grid.AllowDrop=true;grid.MouseDown+=MouseDown;grid.MouseMove+=MouseMove;grid.DragOver+=DragOver;grid.DragDrop+=DragDrop;
    }
    private void MouseDown(object? s,MouseEventArgs e){sourceRow=grid.HitTest(e.X,e.Y).RowIndex;}
    private void MouseMove(object? s,MouseEventArgs e){if(e.Button==MouseButtons.Left&&sourceRow>=0)grid.DoDragDrop(sourceRow,DragDropEffects.Move);}
    private void DragOver(object? s,DragEventArgs e){if(e.Data?.GetDataPresent(typeof(int))!=true){e.Effect=DragDropEffects.None;return;}var client=grid.PointToClient(new Point(e.X,e.Y));int target=grid.HitTest(client.X,client.Y).RowIndex;e.Effect=target>=0&&source.CanMove(sourceRow,target)?DragDropEffects.Move:DragDropEffects.None;}
    private void DragDrop(object? s,DragEventArgs e){if(e.Effect!=DragDropEffects.Move)return;var client=grid.PointToClient(new Point(e.X,e.Y));int target=grid.HitTest(client.X,client.Y).RowIndex;if(target<0||!source.CanMove(sourceRow,target))return;source.Move(sourceRow,target);grid.RefreshRows();grid.ClearSelection();if(target<grid.RowCount)grid.Rows[Math.Min(target,grid.RowCount-1)].Selected=true;RowsReordered?.Invoke(this,EventArgs.Empty);sourceRow=-1;}
    public void Dispose(){grid.MouseDown-=MouseDown;grid.MouseMove-=MouseMove;grid.DragOver-=DragOver;grid.DragDrop-=DragDrop;}
}
