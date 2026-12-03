using RT.WinForms.Core;
using System.ComponentModel;
namespace RT.WinForms.Controls;

public sealed record RTAsyncLookupPage(IReadOnlyList<RTLookupItem> Items,bool HasMore=false,string? ContinuationToken=null);

[DefaultEvent(nameof(ValueChanged))]
public class RTAsyncLookupEdit:UserControl
{
    private readonly RTRoundedTextEdit display=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=38,Text="▼",VisualStyle=RTButtonStyle.Outline};
    private Func<string,string?,CancellationToken,Task<RTAsyncLookupPage>>? provider;
    private RTLookupItem? selected;
    private CancellationTokenSource? activeRequest;
    private long generation;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTLookupItem? SelectedItem{get=>selected;private set{if(Equals(selected,value))return;selected=value;display.Text=value?.Caption??string.Empty;ValueChanged?.Invoke(this,EventArgs.Empty);}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value=>selected?.Key;
    [DefaultValue(300)]public int SearchDelay{get;set;}=300;
    [DefaultValue(50)]public int PageSizeHint{get;set;}=50;
    [DefaultValue(true)]public bool AllowClear{get;set;}=true;
    public event EventHandler? ValueChanged;
    public event EventHandler<RTExceptionEventArgs>? LoadFailed;

    public RTAsyncLookupEdit(){Height=36;Controls.Add(display);Controls.Add(button);button.Click+=async(_,_)=>await OpenAsync();}

    public void SetProvider(Func<string,string?,CancellationToken,Task<RTAsyncLookupPage>> value)=>provider=value??throw new ArgumentNullException(nameof(value));
    public void SetSelection(RTLookupItem? value)=>SelectedItem=value;
    public void ClearSelection(){if(AllowClear)SelectedItem=null;}

    private async Task OpenAsync()
    {
        if(provider is null)throw new InvalidOperationException("SetProvider must be called before opening the lookup.");
        using var form=new Form{Text="Select item",Width=500,Height=520,StartPosition=FormStartPosition.CenterParent,KeyPreview=true};
        RT.WinForms.Core.RTSettings.ApplyTo(form);
        var search=new RTSearchBox{Dock=DockStyle.Top,DebounceMilliseconds=Math.Clamp(SearchDelay,50,5000),PlaceholderText=RT.WinForms.Core.RTLocalization.Text("Common.Search","Search")+"…"};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTLookupItem.Caption),IntegralHeight=false};
        var status=new RTLabel{Dock=DockStyle.Bottom,Height=28,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,0,0,0)};
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};
        var select=new RTButton{Text=RT.WinForms.Core.RTLocalization.Text("Dialog.Select","Select"),DialogResult=DialogResult.OK};
        var more=new RTButton{Text="More",VisualStyle=RTButtonStyle.Outline,Enabled=false};
        var clear=new RTButton{Text=RT.WinForms.Core.RTLocalization.Text("Common.Clear","Clear"),VisualStyle=RTButtonStyle.Flat,Visible=AllowClear};
        buttons.Controls.Add(select);buttons.Controls.Add(more);buttons.Controls.Add(clear);form.Controls.Add(list);form.Controls.Add(search);form.Controls.Add(status);form.Controls.Add(buttons);form.AcceptButton=select;

        string? continuation=null;var all=new List<RTLookupItem>();
        async Task Load(bool append)
        {
            long request=++generation;activeRequest?.Cancel();activeRequest?.Dispose();activeRequest=new CancellationTokenSource();var token=activeRequest.Token;
            status.Text="Loading…";search.Enabled=false;more.Enabled=false;
            try
            {
                var page=await provider(search.Query,append?continuation:null,token);
                if(token.IsCancellationRequested||request!=generation||form.IsDisposed)return;
                if(!append)all.Clear();all.AddRange(page.Items);continuation=page.ContinuationToken;
                list.BeginUpdate();try{list.Items.Clear();list.Items.AddRange(all.Cast<object>().ToArray());if(list.Items.Count>0)list.SelectedIndex=0;}finally{list.EndUpdate();}
                more.Enabled=page.HasMore&&!string.IsNullOrEmpty(continuation);status.Text=$"{all.Count:N0} items"+(page.HasMore?" — more available":string.Empty);
            }
            catch(OperationCanceledException)when(token.IsCancellationRequested){}
            catch(Exception ex){if(request==generation&&!form.IsDisposed){status.Text=ex.Message;LoadFailed?.Invoke(this,new RTExceptionEventArgs(ex));}}
            finally{if(request==generation&&!form.IsDisposed)search.Enabled=true;}
        }

        search.SearchRequested+=async(_,_)=>{continuation=null;await Load(false);};
        more.Click+=async(_,_)=>await Load(true);
        list.DoubleClick+=(_,_)=>{if(list.SelectedItem is RTLookupItem)form.DialogResult=DialogResult.OK;};
        clear.Click+=(_,_)=>{form.Tag="clear";form.DialogResult=DialogResult.OK;};
        form.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape){form.DialogResult=DialogResult.Cancel;form.Close();}};
        form.Shown+=async(_,_)=>await Load(false);

        var result=form.ShowDialog(this);activeRequest?.Cancel();activeRequest?.Dispose();activeRequest=null;
        if(result==DialogResult.OK)
        {
            if(Equals(form.Tag,"clear"))SelectedItem=null;
            else if(list.SelectedItem is RTLookupItem item)SelectedItem=item;
        }
    }

    protected override void Dispose(bool disposing){if(disposing){activeRequest?.Cancel();activeRequest?.Dispose();activeRequest=null;}base.Dispose(disposing);}
}