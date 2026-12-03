namespace RT.WinForms.TreeList;
public sealed class RTTreeDragDropBehavior:IDisposable
{
    private readonly RTTreeList tree;
    private string? sourceKey;
    public event EventHandler? NodeMoved;
    public RTTreeDragDropBehavior(RTTreeList tree)
    {
        this.tree=tree??throw new ArgumentNullException(nameof(tree));tree.AllowDrop=true;
        tree.MouseDown+=MouseDown;tree.MouseMove+=MouseMove;tree.DragOver+=DragOver;tree.DragDrop+=DragDrop;
    }
    private void MouseDown(object? s,MouseEventArgs e){int row=tree.HitTest(e.X,e.Y).RowIndex;sourceKey=row>=0?tree.Rows[row].Cells[0].OwningRow is not null?GetKey(row):null:null;}
    private string? GetKey(int row){if(row<0||row>=tree.RowCount)return null;var current=tree.CurrentCell;try{tree.CurrentCell=tree.Rows[row].Cells[0];return tree.SelectedKey;}finally{if(current is not null&&current.RowIndex<tree.RowCount)tree.CurrentCell=current;}}
    private void MouseMove(object? s,MouseEventArgs e){if(e.Button==MouseButtons.Left&&sourceKey is not null)tree.DoDragDrop(sourceKey,DragDropEffects.Move);}
    private void DragOver(object? s,DragEventArgs e)
    {
        if(e.Data?.GetDataPresent(typeof(string))!=true){e.Effect=DragDropEffects.None;return;}
        var p=tree.PointToClient(new Point(e.X,e.Y));int row=tree.HitTest(p.X,p.Y).RowIndex;string? target=GetKey(row);
        e.Effect=target is not null&&target!=sourceKey?DragDropEffects.Move:DragDropEffects.None;
    }
    private void DragDrop(object? s,DragEventArgs e)
    {
        if(e.Effect!=DragDropEffects.Move||sourceKey is null)return;var p=tree.PointToClient(new Point(e.X,e.Y));int row=tree.HitTest(p.X,p.Y).RowIndex;string? target=GetKey(row);
        if(target is not null&&tree.MoveNode(sourceKey,target)){tree.Expand(target);tree.SelectNode(sourceKey);NodeMoved?.Invoke(this,EventArgs.Empty);}sourceKey=null;
    }
    public void Dispose(){tree.MouseDown-=MouseDown;tree.MouseMove-=MouseMove;tree.DragOver-=DragOver;tree.DragDrop-=DragDrop;}
}
