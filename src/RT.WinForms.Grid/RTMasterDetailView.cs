using RT.WinForms.Core;
using System.ComponentModel;
namespace RT.WinForms.Grid;
public class RTMasterDetailView:UserControl
{
    private readonly SplitContainer split=new(){Dock=DockStyle.Fill,Orientation=Orientation.Horizontal};
    private readonly RTGridControl master=new(){Dock=DockStyle.Fill},detail=new(){Dock=DockStyle.Fill};
    private readonly Label loading=new(){Dock=DockStyle.Top,Height=24,Text="Loading...",Visible=false,TextAlign=ContentAlignment.MiddleLeft};
    private Func<int,IRTGridSource>? detailFactory;
    private Func<int,CancellationToken,Task<IRTGridSource>>? asyncDetailFactory;
    private RTGridColumn[] detailColumns=Array.Empty<RTGridColumn>();
    private CancellationTokenSource? detailCts;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTGridControl Master=>master;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTGridControl Detail=>detail;
    public event EventHandler<RTExceptionEventArgs>? DetailLoadFailed;
    public RTMasterDetailView(){split.Panel1.Controls.Add(master);split.Panel2.Controls.Add(detail);split.Panel2.Controls.Add(loading);Controls.Add(split);master.SelectionChanged+=async(_,_)=>await RefreshDetailAsync();}
    public void Bind(IRTGridSource source,IEnumerable<RTGridColumn> columns,Func<int,IRTGridSource> details,IEnumerable<RTGridColumn> detailDefinitions)
    {asyncDetailFactory=null;detailFactory=null;detailColumns=detailDefinitions.ToArray();master.SetSource(source,columns);detailFactory=details;_ = RefreshDetailAsync();}
    public void BindAsync(IRTGridSource source,IEnumerable<RTGridColumn> columns,Func<int,CancellationToken,Task<IRTGridSource>> details,IEnumerable<RTGridColumn> detailDefinitions)
    {detailFactory=null;asyncDetailFactory=null;detailColumns=detailDefinitions.ToArray();master.SetSource(source,columns);asyncDetailFactory=details;_ = RefreshDetailAsync();}
    public void RefreshDetail()=>_ = RefreshDetailAsync();
    public async Task RefreshDetailAsync()
    {
        int row=master.CurrentCell?.RowIndex??-1;detailCts?.Cancel();detailCts?.Dispose();detailCts=new();var token=detailCts.Token;
        if(row<0){detail.SetSource(new EmptySource(),detailColumns);return;}
        loading.Visible=asyncDetailFactory is not null;
        try
        {
            IRTGridSource result;
            if(asyncDetailFactory is not null)result=await asyncDetailFactory(row,token);
            else if(detailFactory is not null)result=detailFactory(row);
            else return;
            if(!token.IsCancellationRequested&&!IsDisposed)detail.SetSource(result??new EmptySource(),detailColumns);
        }
        catch(OperationCanceledException)when(token.IsCancellationRequested){}
        catch(Exception ex){if(!token.IsCancellationRequested&&!IsDisposed){detail.SetSource(new EmptySource(),detailColumns);DetailLoadFailed?.Invoke(this,new RTExceptionEventArgs(ex));}}
        finally{if(!token.IsCancellationRequested&&!IsDisposed)loading.Visible=false;}
    }
    private sealed class EmptySource:IRTGridSource{public int RowCount=>0;public object? GetValue(int row,string column)=>throw new ArgumentOutOfRangeException(nameof(row));}
    protected override void Dispose(bool disposing){if(disposing){detailCts?.Cancel();detailCts?.Dispose();}base.Dispose(disposing);}
}