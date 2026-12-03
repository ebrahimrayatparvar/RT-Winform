using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Spreadsheet;

public static class RTSpreadsheetFilterDialog
{
    private sealed record ColumnItem(int Index,string Caption){public override string ToString()=>Caption;}
    private sealed record FilterItem(RTSpreadsheetFilter Filter,string Caption){public override string ToString()=>Caption;}

    public static bool Show(IWin32Window owner,RTSpreadsheetControl sheet)
    {
        ArgumentNullException.ThrowIfNull(owner);ArgumentNullException.ThrowIfNull(sheet);
        var range=sheet.SelectedRange??sheet.ActiveFilterRange??new RTCellRange(new(0,0),new(Math.Max(0,sheet.Model.UsedRowCount-1),Math.Max(0,sheet.Model.UsedColumnCount-1)));
        using var form=new Form{Text=RTLocalization.Text("Spreadsheet.Filter","Filter"),StartPosition=FormStartPosition.CenterParent,Width=650,Height=500,MinimizeBox=false,MaximizeBox=false};
        var rangeText=new RTRoundedTextEdit{Width=150,Text=range.ToString()};
        var column=new RTComboBox{Width=150,DropDownStyle=ComboBoxStyle.DropDownList};
        var op=new RTComboBox{Width=160,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTSpreadsheetFilterOperator>()};
        var value=new RTRoundedTextEdit{Width=170};
        var header=new RTCheckBox{Text=RTLocalization.Text("Spreadsheet.HasHeader","Has header"),Checked=true,AutoSize=true};
        var add=new RTButton{Text=RTLocalization.Text("Common.Add","Add"),Width=80,VisualStyle=RTButtonStyle.Outline};
        var remove=new RTButton{Text=RTLocalization.Text("Common.Remove","Remove"),Width=90,VisualStyle=RTButtonStyle.Outline};
        var filters=new ListBox{Dock=DockStyle.Fill};
        var top=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=92,Padding=new Padding(5),WrapContents=true};
        top.Controls.AddRange(new Control[]{rangeText,column,op,value,header,add,remove});
        var bottom=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=50,FlowDirection=FlowDirection.RightToLeft};
        var apply=new RTButton{Text=RTLocalization.Text("Common.Apply","Apply"),DialogResult=DialogResult.OK};
        var clear=new RTButton{Text=RTLocalization.Text("Spreadsheet.ClearFilter","Clear filter"),VisualStyle=RTButtonStyle.Outline};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        bottom.Controls.Add(apply);bottom.Controls.Add(clear);bottom.Controls.Add(cancel);form.Controls.Add(filters);form.Controls.Add(top);form.Controls.Add(bottom);form.AcceptButton=apply;form.CancelButton=cancel;

        void ReloadColumns()
        {
            if(!RTCellRange.TryParse(rangeText.Text,out var current))return;column.Items.Clear();
            for(int col=current.FirstColumn;col<=Math.Min(current.LastColumn,sheet.SheetColumns-1);col++)
            {
                string caption=RTCellAddress.ColumnName(col);
                if(header.Checked&&current.FirstRow<sheet.SheetRows){string text=Convert.ToString(sheet.GetCell(current.FirstRow,col),System.Globalization.CultureInfo.CurrentCulture)??"";if(!string.IsNullOrWhiteSpace(text))caption+=" · "+text;}
                column.Items.Add(new ColumnItem(col,caption));
            }
            if(column.Items.Count>0)column.SelectedIndex=0;
        }
        ReloadColumns();rangeText.TextChanged+=(_,_)=>ReloadColumns();header.CheckedChanged+=(_,_)=>ReloadColumns();

        foreach(var existing in sheet.ActiveFilters)
        {
            string caption=RTCellAddress.ColumnName(existing.Column)+" "+existing.Operator+" "+existing.Value;filters.Items.Add(new FilterItem(existing,caption));
        }

        add.Click+=(_,_)=>{
            if(column.SelectedItem is not ColumnItem selected||op.SelectedItem is not RTSpreadsheetFilterOperator operation)return;
            string? filterValue=operation is RTSpreadsheetFilterOperator.IsBlank or RTSpreadsheetFilterOperator.IsNotBlank?null:value.Text;
            var filter=new RTSpreadsheetFilter(selected.Index,operation,filterValue);filters.Items.Add(new FilterItem(filter,selected.Caption+" · "+operation+(filterValue is null?"":" · "+filterValue)));
        };
        remove.Click+=(_,_)=>{if(filters.SelectedIndex>=0)filters.Items.RemoveAt(filters.SelectedIndex);};
        clear.Click+=(_,_)=>{sheet.ClearFilters();form.DialogResult=DialogResult.Cancel;form.Close();};
        apply.Click+=(_,_)=>{
            if(!RTCellRange.TryParse(rangeText.Text,out var selectedRange)){form.DialogResult=DialogResult.None;RTMessageBox.Show(form,RTLocalization.Text("Spreadsheet.InvalidRange","Enter a valid cell range."),form.Text);return;}
            try{sheet.ApplyFilters(selectedRange,filters.Items.Cast<FilterItem>().Select(x=>x.Filter),header.Checked);}
            catch(Exception ex){form.DialogResult=DialogResult.None;RTMessageBox.Show(form,ex.Message,form.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        };
        return form.ShowDialog(owner)==DialogResult.OK;
    }
}
