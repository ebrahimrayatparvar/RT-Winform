using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public static class RTSpreadsheetNameManager
{
    private sealed record Item(string Name,string Range){public override string ToString()=>Name+" = "+Range;}

    public static bool Show(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.NameManager","Name manager"),StartPosition=FormStartPosition.CenterParent,Width=570,Height=440,MinimizeBox=false,MaximizeBox=false};
        var list=new ListBox{Dock=DockStyle.Fill};
        var name=new RTRoundedTextEdit{Width=180,PlaceholderText=RTLocalization.Text("Spreadsheet.Name","Name")};
        var range=new RTRoundedTextEdit{Width=180,PlaceholderText="A1:D20"};
        var top=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=48,WrapContents=false,Padding=new Padding(5)};
        var add=new RTButton{Text=RTLocalization.Text("Common.Apply","Apply"),Width=90};
        var fromSelection=new RTButton{Text=RTLocalization.Text("Spreadsheet.UseSelection","Use selection"),Width=120,VisualStyle=RTButtonStyle.Outline};
        top.Controls.Add(name);top.Controls.Add(range);top.Controls.Add(add);top.Controls.Add(fromSelection);

        var bottom=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(5)};
        var close=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK,Width=90};
        var remove=new RTButton{Text=RTLocalization.Text("Common.Remove","Remove"),Width=90,VisualStyle=RTButtonStyle.Outline};
        bottom.Controls.Add(close);bottom.Controls.Add(remove);

        form.Controls.Add(list);form.Controls.Add(top);form.Controls.Add(bottom);form.AcceptButton=close;

        void Reload(string? select=null)
        {
            list.BeginUpdate();try{list.Items.Clear();foreach(var pair in sheet.Model.NamedRanges.OrderBy(x=>x.Key,StringComparer.CurrentCultureIgnoreCase))list.Items.Add(new Item(pair.Key,pair.Value.ToString()));}
            finally{list.EndUpdate();}
            if(select is not null)for(int i=0;i<list.Items.Count;i++)if(list.Items[i] is Item item&&item.Name.Equals(select,StringComparison.OrdinalIgnoreCase)){list.SelectedIndex=i;break;}
        }

        list.SelectedIndexChanged+=(_,_)=>{if(list.SelectedItem is Item item){name.Text=item.Name;range.Text=item.Range;}};
        fromSelection.Click+=(_,_)=>{if(sheet.SelectedRange is RTCellRange selected)range.Text=selected.ToString();};
        add.Click+=(_,_)=>{
            if(!RTCellRange.TryParse(range.Text,out var parsed)){RTMessageBox.Show(form,RTLocalization.Text("Spreadsheet.InvalidRange","Enter a valid cell range."),form.Text);return;}
            string key=name.Text.Trim();if(key.Length==0){RTMessageBox.Show(form,RTLocalization.Text("Spreadsheet.InvalidName","Enter a valid range name."),form.Text);return;}
            try{sheet.Model.DefineName(key,parsed);Reload(key);}catch(ArgumentException ex){RTMessageBox.Show(form,ex.Message,form.Text);}
        };
        remove.Click+=(_,_)=>{if(list.SelectedItem is Item item){sheet.Model.RemoveName(item.Name);Reload();name.Text="";range.Text="";}};

        if(sheet.SelectedRange is RTCellRange initial)range.Text=initial.ToString();Reload();
        return form.ShowDialog(owner)==DialogResult.OK;
    }
}
