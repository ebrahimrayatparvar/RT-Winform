using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public static class RTGridFilterDialog
{
    public static bool TryEdit(IWin32Window owner,RTGridColumn column,RTFilter? initial,out RTFilter? filter)
    {
        filter=initial;
        using var form=new Form{Text=RTLocalization.Text("Grid.Filter","Filter")+": "+column.Caption,Width=420,Height=205,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false};
        var op=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
        var type=Nullable.GetUnderlyingType(column.ValueType)??column.ValueType;
        op.DataSource=Enum.GetValues<RTFilterOperator>().Where(x=>type==typeof(string)||x is not (RTFilterOperator.Contains or RTFilterOperator.StartsWith)).ToArray();
        if(initial is not null)op.SelectedItem=initial.Operator;
        var text=new TextBox{Dock=DockStyle.Top,Text=initial?.Value switch{DateTime d=>RT.WinForms.Core.RTCalendar.Format(d),DateOnly d=>RT.WinForms.Core.RTCalendar.Format(d.ToDateTime(TimeOnly.MinValue)),var v=>Convert.ToString(v)??""}};
        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=44};
        var ok=new Button{Text=RTLocalization.Text("Common.Apply","Apply")};var clear=new Button{Text=RTLocalization.Text("Common.Clear","Clear"),DialogResult=DialogResult.Retry};var cancel=new Button{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel};
        RTFilter? candidate=null;
        ok.Click+=(_,_)=>{var selected=(RTFilterOperator)op.SelectedItem!;object? value=null;if(selected is not (RTFilterOperator.IsNull or RTFilterOperator.IsNotNull)&&!RTGridQuery.TryParseValue(text.Text,column.ValueType,out value)){MessageBox.Show(form,"Invalid value for this column.");return;}candidate=new RTFilter(column.Key,selected,value);form.DialogResult=DialogResult.OK;};
        buttons.Controls.AddRange(new Control[]{ok,clear,cancel});form.Controls.Add(text);form.Controls.Add(op);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;RTGridUi.ApplyDialog(form);
        var result=form.ShowDialog(owner);if(result==DialogResult.Retry){filter=null;return true;}if(result!=DialogResult.OK)return false;filter=candidate;return true;
    }
}