using System.ComponentModel;
namespace RT.WinForms.Controls;
public sealed class RTSearchEventArgs:EventArgs{public string Query{get;}public RTSearchEventArgs(string query)=>Query=query;}
[DefaultEvent(nameof(SearchRequested))]
public class RTSearchBox:UserControl
{
    private readonly RTRoundedTextEdit editor=new(){Dock=DockStyle.Fill,PlaceholderText="Search…"};
    private readonly RTButton clear=new(){Dock=DockStyle.Right,Width=36,Text="×",VisualStyle=RTButtonStyle.Flat};
    private readonly System.Windows.Forms.Timer debounce=new(){Interval=300};
    private int delay=300;
    [DefaultValue(300)]public int DebounceMilliseconds{get=>delay;set{delay=Math.Clamp(value,0,5000);debounce.Interval=Math.Max(1,delay);}}
    [DefaultValue("")]public string Query{get=>editor.Text;set=>editor.Text=value??string.Empty;}
    [DefaultValue("Search…")]public string PlaceholderText{get=>editor.PlaceholderText;set=>editor.PlaceholderText=value??string.Empty;}
    public event EventHandler<RTSearchEventArgs>? SearchRequested;
    public event EventHandler<RTSearchEventArgs>? SearchSubmitted;
    public event EventHandler? QueryChanged;
    public RTSearchBox()
    {
        Height=36;Controls.Add(editor);Controls.Add(clear);
        editor.TextChanged+=(_,_)=>{QueryChanged?.Invoke(this,EventArgs.Empty);debounce.Stop();if(delay==0)RaiseSearch();else debounce.Start();};
        editor.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;debounce.Stop();RaiseSubmitted();RaiseSearch();}else if(e.KeyCode==Keys.Escape){editor.Clear();e.SuppressKeyPress=true;}};
        clear.Click+=(_,_)=>{editor.Clear();editor.Focus();};
        debounce.Tick+=(_,_)=>{debounce.Stop();RaiseSearch();};
    }
    private void RaiseSearch()=>SearchRequested?.Invoke(this,new(editor.Text.Trim()));
    private void RaiseSubmitted()=>SearchSubmitted?.Invoke(this,new(editor.Text.Trim()));
    protected override void Dispose(bool disposing){if(disposing)debounce.Dispose();base.Dispose(disposing);}
}