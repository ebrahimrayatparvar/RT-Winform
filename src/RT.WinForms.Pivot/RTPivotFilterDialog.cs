using RT.WinForms.Controls;
using RT.WinForms.Core;
using RT.WinForms.Grid;

namespace RT.WinForms.Pivot;

public static class RTPivotFilterDialog
{
    private sealed record Item(RTFilter Filter,string Caption){public override string ToString()=>Caption;}

    public static bool Show<T>(IWin32Window owner,IReadOnlyList<RTPivotField<T>> fields,IEnumerable<RTFilter> current,out RTFilter[] result)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(fields);result=current?.ToArray()??Array.Empty<RTFilter>();
        using var form=new Form{Text=RTLocalization.Text("Pivot.Filters","Pivot filters"),StartPosition=FormStartPosition.CenterParent,Width=680,Height=500,MinimizeBox=false,MaximizeBox=false};
        var field=new RTComboBox{Width=190,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=fields.ToArray(),DisplayMember=nameof(RTPivotField<T>.Caption)};
        var op=new RTComboBox{Width=155,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTFilterOperator>()};
        var value=new RTRoundedTextEdit{Width=190};
        var add=new RTButton{Text=RTLocalization.Text("Common.Add","Add"),Width=80,VisualStyle=RTButtonStyle.Outline};
        var remove=new RTButton{Text=RTLocalization.Text("Common.Remove","Remove"),Width=90,VisualStyle=RTButtonStyle.Outline};
        var list=new ListBox{Dock=DockStyle.Fill};
        var top=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=52,Padding=new Padding(5),WrapContents=false};top.Controls.AddRange(new Control[]{field,op,value,add,remove});
        var bottom=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var apply=new RTButton{Text=RTLocalization.Text("Common.Apply","Apply"),DialogResult=DialogResult.OK};
        var clear=new RTButton{Text=RTLocalization.Text("Pivot.ClearFilters","Clear filters"),VisualStyle=RTButtonStyle.Outline};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        bottom.Controls.Add(apply);bottom.Controls.Add(clear);bottom.Controls.Add(cancel);form.Controls.Add(list);form.Controls.Add(top);form.Controls.Add(bottom);form.AcceptButton=apply;form.CancelButton=cancel;

        string Caption(RTFilter filter)
        {
            string label=fields.FirstOrDefault(x=>x.Key==filter.Column)?.Caption??filter.Column;
            return label+" · "+filter.Operator+(filter.Operator is RTFilterOperator.IsNull or RTFilterOperator.IsNotNull?"":" · "+Convert.ToString(filter.Value,System.Globalization.CultureInfo.CurrentCulture));
        }
        foreach(var filter in result)list.Items.Add(new Item(filter,Caption(filter)));

        void UpdateValueState(){if(op.SelectedItem is RTFilterOperator selected)value.Enabled=selected is not RTFilterOperator.IsNull and not RTFilterOperator.IsNotNull;}
        op.SelectedIndexChanged+=(_,_)=>UpdateValueState();UpdateValueState();

        add.Click+=(_,_)=>{
            if(field.SelectedItem is not RTPivotField<T> selected||op.SelectedItem is not RTFilterOperator operation)return;
            object? parsed=null;
            if(operation is not RTFilterOperator.IsNull and not RTFilterOperator.IsNotNull&&!RTGridQuery.TryParseValue(value.Text,selected.ValueType,out parsed))
            {
                RTMessageBox.Show(form,RTLocalization.Text("Pivot.InvalidFilterValue","The filter value is invalid for the selected field."),form.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);return;
            }
            var filter=new RTFilter(selected.Key,operation,parsed);list.Items.Add(new Item(filter,Caption(filter)));value.Text="";
        };
        remove.Click+=(_,_)=>{if(list.SelectedIndex>=0)list.Items.RemoveAt(list.SelectedIndex);};
        clear.Click+=(_,_)=>list.Items.Clear();
        if(form.ShowDialog(owner)!=DialogResult.OK)return false;result=list.Items.Cast<Item>().Select(x=>x.Filter).ToArray();return true;
    }
}
