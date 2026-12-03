using System.ComponentModel;
namespace RT.WinForms.Controls;
public sealed record RTLookupItem(object Key,string Caption);
[DefaultEvent(nameof(ValueChanged))]
public class RTLookupEdit:UserControl
{
    private readonly RTRoundedTextEdit text=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=36,Text="▼",VisualStyle=RTButtonStyle.Outline};
    private RTLookupItem[] items=Array.Empty<RTLookupItem>();
    private object? value;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value{get=>value;set{if(Equals(this.value,value))return;this.value=value;RefreshCaption();ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTLookupEdit(){Height=36;Controls.Add(text);Controls.Add(button);button.Click+=(_,_)=>Open();}
    public void SetItems(IEnumerable<RTLookupItem> values){var list=values.ToArray();if(list.Any(i=>i.Key is null)||list.Select(i=>i.Key).Distinct().Count()!=list.Length)throw new ArgumentException("Lookup keys must be nonnull and unique.");items=list;if(value is not null&&!items.Any(i=>Equals(i.Key,value)))Value=null;RefreshCaption();}
    private void RefreshCaption()=>text.Text=items.FirstOrDefault(i=>Equals(i.Key,value))?.Caption??"";
    private void Open()
    {
        using var form=new Form{Text="Select item",Width=420,Height=420,StartPosition=FormStartPosition.CenterParent};
        var search=new RTRoundedTextEdit{Dock=DockStyle.Top,PlaceholderText="Search..."};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTLookupItem.Caption)};
        var ok=new RTButton{Text="Select",Dock=DockStyle.Bottom,DialogResult=DialogResult.OK};
        void Refresh(){list.BeginUpdate();try{list.Items.Clear();list.Items.AddRange(items.Where(i=>i.Caption.Contains(search.Text,StringComparison.CurrentCultureIgnoreCase)).Cast<object>().ToArray());if(list.Items.Count>0)list.SelectedIndex=0;}finally{list.EndUpdate();}}
        search.TextChanged+=(_,_)=>Refresh();list.DoubleClick+=(_,_)=>{if(list.SelectedItem is RTLookupItem)form.DialogResult=DialogResult.OK;};form.Controls.Add(list);form.Controls.Add(search);form.Controls.Add(ok);form.AcceptButton=ok;Refresh();if(form.ShowDialog(this)==DialogResult.OK&&list.SelectedItem is RTLookupItem selected)Value=selected.Key;
    }
}