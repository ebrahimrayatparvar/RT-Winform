using RT.WinForms.Core;
using System.ComponentModel;
namespace RT.WinForms.Controls;
public sealed record RTLookupItem(object Key,string Caption);
public interface IRTLookupProvider
{
    Task<IReadOnlyList<RTLookupItem>> SearchAsync(string query,int offset,int count,CancellationToken cancellationToken);
    Task<RTLookupItem?> FindAsync(object key,CancellationToken cancellationToken);
}
[DefaultEvent(nameof(ValueChanged))]
public class RTLookupEdit:UserControl
{
    private readonly RTRoundedTextEdit text=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=36,Text="▼",VisualStyle=RTButtonStyle.Outline};
    private RTLookupItem[] items=Array.Empty<RTLookupItem>();
    private IRTLookupProvider? provider;
    private object? value;
    private CancellationTokenSource? resolveCts;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value{get=>value;set{if(Equals(this.value,value))return;this.value=value;_ = RefreshCaptionAsync();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(50)]public int PageSize{get;set;}=50;
    public event EventHandler? ValueChanged;
    public event EventHandler<RTExceptionEventArgs>? LoadFailed;
    public RTLookupEdit(){Height=36;Controls.Add(text);Controls.Add(button);button.Click+=async(_,_)=>await OpenAsync();}
    public void SetItems(IEnumerable<RTLookupItem> values){provider=null;var list=values.ToArray();Validate(list);items=list;if(value is not null&&!items.Any(i=>Equals(i.Key,value)))value=null;RefreshCaptionLocal();}
    public void SetProvider(IRTLookupProvider value){provider=value??throw new ArgumentNullException(nameof(value));items=Array.Empty<RTLookupItem>();_ = RefreshCaptionAsync();}
    private static void Validate(RTLookupItem[] list){if(list.Any(i=>i.Key is null)||list.Select(i=>i.Key).Distinct().Count()!=list.Length)throw new ArgumentException("Lookup keys must be nonnull and unique.");}
    private void RefreshCaptionLocal()=>text.Text=items.FirstOrDefault(i=>Equals(i.Key,value))?.Caption??"";
    private async Task RefreshCaptionAsync()
    {
        if(provider is null){RefreshCaptionLocal();return;}resolveCts?.Cancel();resolveCts?.Dispose();resolveCts=new();var token=resolveCts.Token;
        if(value is null){text.Text="";return;}
        try{var item=await provider.FindAsync(value,token);if(!token.IsCancellationRequested&&!IsDisposed)text.Text=item?.Caption??"";}
        catch(OperationCanceledException)when(token.IsCancellationRequested){}
        catch(Exception ex){if(!token.IsCancellationRequested&&!IsDisposed)LoadFailed?.Invoke(this,new RTExceptionEventArgs(ex));}
    }
    private async Task OpenAsync()
    {
        using var form=new Form{Text="Select item",Width=440,Height=480,StartPosition=FormStartPosition.CenterParent};
        var search=new RTRoundedTextEdit{Dock=DockStyle.Top,PlaceholderText="Search..."};
        var list=new RTListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTLookupItem.Caption)};
        var footer=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=44,FlowDirection=FlowDirection.RightToLeft};
        var more=new RTButton{Text="More",Width=90,VisualStyle=RTButtonStyle.Outline};var ok=new RTButton{Text="Select",Width=90,DialogResult=DialogResult.OK};
        footer.Controls.Add(ok);footer.Controls.Add(more);form.Controls.Add(list);form.Controls.Add(search);form.Controls.Add(footer);form.AcceptButton=ok;
        CancellationTokenSource? request=null;int offset=0;string currentQuery="";
        async Task Load(bool append)
        {
            request?.Cancel();request?.Dispose();request=new();var token=request.Token;string query=search.Text.Trim();if(!append||query!=currentQuery){offset=0;currentQuery=query;list.Items.Clear();}
            try
            {
                IReadOnlyList<RTLookupItem> batch;
                if(provider is null)batch=items.Where(i=>i.Caption.Contains(query,StringComparison.CurrentCultureIgnoreCase)).Skip(offset).Take(PageSize).ToArray();
                else batch=await provider.SearchAsync(query,offset,PageSize,token);
                if(token.IsCancellationRequested)return;foreach(var item in batch)list.Items.Add(item);offset+=batch.Count;more.Enabled=batch.Count==PageSize;if(list.Items.Count>0&&list.SelectedIndex<0)list.SelectedIndex=0;
            }
            catch(OperationCanceledException)when(token.IsCancellationRequested){}
            catch(Exception ex){if(!token.IsCancellationRequested)LoadFailed?.Invoke(this,new RTExceptionEventArgs(ex));}
        }
        var debounce=new System.Windows.Forms.Timer{Interval=250};debounce.Tick+=async(_,_)=>{debounce.Stop();await Load(false);};
        search.TextChanged+=(_,_)=>{debounce.Stop();debounce.Start();};more.Click+=async(_,_)=>await Load(true);list.DoubleClick+=(_,_)=>{if(list.SelectedItem is RTLookupItem)form.DialogResult=DialogResult.OK;};
        await Load(false);if(form.ShowDialog(this)==DialogResult.OK&&list.SelectedItem is RTLookupItem selected)Value=selected.Key;
        debounce.Dispose();request?.Cancel();request?.Dispose();
    }
    protected override void Dispose(bool disposing){if(disposing){resolveCts?.Cancel();resolveCts?.Dispose();}base.Dispose(disposing);}
}