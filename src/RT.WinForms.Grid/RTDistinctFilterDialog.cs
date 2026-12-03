using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public static class RTDistinctFilterDialog
{
    private sealed record Item(object? Value,string Caption);
    public static bool TrySelect(IWin32Window owner,string caption,IReadOnlyList<object?> values,IReadOnlySet<object?>? initial,out HashSet<object?>? selected)
    {
        selected=null;using var form=new Form{Text=RTLocalization.Text("Grid.Values","Values")+": "+caption,Width=390,Height=520,StartPosition=FormStartPosition.CenterParent};
        var search=new TextBox{Dock=DockStyle.Top,PlaceholderText=RTLocalization.Text("Common.Search","Search")+"..."};
        var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,DisplayMember=nameof(Item.Caption)};
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=44,FlowDirection=FlowDirection.RightToLeft};
        var ok=new Button{Text=RTLocalization.Text("Common.Apply","Apply"),DialogResult=DialogResult.OK,Width=90};var all=new Button{Text=RTLocalization.Text("Grid.SelectAll","Select all"),Width=90};var none=new Button{Text=RTLocalization.Text("Common.Clear","Clear"),Width=90};
        buttons.Controls.Add(ok);buttons.Controls.Add(all);buttons.Controls.Add(none);form.Controls.Add(list);form.Controls.Add(search);form.Controls.Add(buttons);form.AcceptButton=ok;RTGridUi.ApplyDialog(form);
        var items=values.Select(v=>new Item(v,v is null?"(null)":Convert.ToString(v)??"")).ToArray();
        var chosen=initial is null?items.Select(x=>x.Value).ToHashSet():initial.ToHashSet();
        void Refresh(){list.BeginUpdate();try{list.Items.Clear();foreach(var item in items.Where(i=>i.Caption.Contains(search.Text,StringComparison.CurrentCultureIgnoreCase))){int ix=list.Items.Add(item);if(chosen.Contains(item.Value))list.SetItemChecked(ix,true);}}finally{list.EndUpdate();}}
        void CaptureVisible(){foreach(var item in list.Items.Cast<Item>())if(list.GetItemChecked(list.Items.IndexOf(item)))chosen.Add(item.Value);else chosen.Remove(item.Value);}
        search.TextChanged+=(_,_)=>{CaptureVisible();Refresh();};all.Click+=(_,_)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,true);};none.Click+=(_,_)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,false);};Refresh();
        if(form.ShowDialog(owner)!=DialogResult.OK)return false;CaptureVisible();selected=chosen;return true;
    }
}