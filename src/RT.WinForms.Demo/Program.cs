using RT.WinForms.Core;
using RT.WinForms.Controls;
using RT.WinForms.Grid;
using RT.WinForms.TreeList;
using RT.WinForms.Pivot;
using RT.WinForms.Export;

internal static class Program
{
    private sealed record Order(int Id,string Region,string Product,DateTime Date,decimal Total);
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var form=new Form{Text="RT WinForms | Component Gallery",Width=1200,Height=760,AutoScaleMode=AutoScaleMode.Dpi,StartPosition=FormStartPosition.CenterScreen};
        var toolbar=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=62,Padding=new Padding(8)};
        var tabs=new RTTabControl{Dock=DockStyle.Fill};
        form.Controls.Add(tabs);form.Controls.Add(toolbar);
        var skins=new RTComboBox{Width=170,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTSkin>()};
        skins.SelectedIndexChanged+=(_,_)=>{if(skins.SelectedItem is RTSkin skin)RTThemeManager.Apply(skin);};
        var calendars=new RTComboBox{Width=140,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTCalendarKind>()};
        calendars.SelectedIndexChanged+=(_,_)=>{if(calendars.SelectedItem is RTCalendarKind kind)RTCalendar.Apply(kind);};
        var rtl=new RTToggleSwitch{Text="RTL",Width=100};rtl.CheckedChanged+=(_,_)=>{form.RightToLeft=rtl.Checked?RightToLeft.Yes:RightToLeft.No;form.RightToLeftLayout=rtl.Checked;tabs.RightToLeftLayout=rtl.Checked;};
        toolbar.Controls.AddRange(new Control[]{skins,calendars,rtl});
        TabPage Page(string title){var p=new TabPage(title);tabs.TabPages.Add(p);return p;}
        void ApplyTheme(){var t=RTThemeManager.Current;form.BackColor=t.Surface;form.ForeColor=t.Text;foreach(TabPage p in tabs.TabPages){p.BackColor=t.Surface;p.ForeColor=t.Text;}}
        EventHandler changed=(_,_)=>ApplyTheme();RTThemeManager.Changed+=changed;
        var gallery=new RTFlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(16)};
        Page("Buttons & Editors").Controls.Add(gallery);
        foreach(var shape in Enum.GetValues<RTButtonShape>())foreach(var style in Enum.GetValues<RTButtonStyle>())gallery.Controls.Add(new RTButton{Shape=shape,VisualStyle=style,Text=shape==RTButtonShape.Circle?"✓":shape+" / "+style,Size=shape==RTButtonShape.Circle?new Size(48,48):new Size(155,42)});
        gallery.Controls.AddRange(new Control[]{new RTTextBox{PlaceholderText="Search...",Width=220},new RTMemoEdit{Text="Multiline editor",Width=220,Height=80},new RTDateEdit{Value=DateTime.Today,Width=150},new RTSpinEdit{Maximum=1000000,DecimalPlaces=2,Value=125.50m,Width=150},new RTCheckBox{Text="Check option",Checked=true},new RTRadioButton{Text="Radio option"},new RTToggleSwitch{Text="Enabled",Checked=true},new RTProgressBar{Value=65},new RTTrackBar{Maximum=100,Value=65}});
        var containers=Page("Containers & Dialogs");var split=new RTSplitContainer{Dock=DockStyle.Fill};containers.Controls.Add(split);
        var group=new RTGroupPanel{Text="Dialog samples",Dock=DockStyle.Fill};split.Panel1.Controls.Add(group);var flow=new RTFlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12)};group.Controls.Add(flow);
        var colorButton=new RTButton{Text="Select color"};colorButton.Click+=(_,_)=>{if(RTColorDialog.TrySelect(form,RTThemeManager.Current.Accent,out var color))RTThemeManager.Apply(RTThemeManager.Current with{Accent=color});};
        var fontButton=new RTButton{Text="Select font"};Font? selectedFont=null;fontButton.Click+=(_,_)=>{var next=RTFontDialog.Select(form,form.Font);if(next is null)return;var previous=selectedFont;selectedFont=next;form.Font=next;previous?.Dispose();};
        var message=new RTButton{Text="Show message"};message.Click+=(_,_)=>RTMessageBox.Show(form,"Welcome to RT WinForms","Component Gallery");
        flow.Controls.AddRange(new Control[]{colorButton,fontButton,message});split.Panel2.Controls.Add(new RTPanel{Dock=DockStyle.Fill,Padding=new Padding(12),Controls={new RTLabel{Text="Container preview"}}});
        var orders=Enumerable.Range(1,100000).Select(i=>new Order(i,new[]{"North","South","East","West"}[i%4],new[]{"Hardware","Software","Services"}[i%3],new DateTime(2026,1,1).AddDays(i%365),i%1000+0.50m)).ToArray();
        var columns=new[]{new RTGridColumn("Id","Order ID",typeof(int)),new RTGridColumn("Region","Region",typeof(string)),new RTGridColumn("Product","Product",typeof(string)),new RTGridColumn("Date","Order date",typeof(DateTime)),new RTGridColumn("Total","Total",typeof(decimal))};
        var source=new RTMemoryGridSource<Order>(orders,new Dictionary<string,Func<Order,object?>>{{"Id",o=>o.Id},{"Region",o=>o.Region},{"Product",o=>o.Product},{"Date",o=>o.Date},{"Total",o=>o.Total}});
        var grid=new RTGridControl{Dock=DockStyle.Fill};grid.SetSource(source,columns);
        var gridPage=Page("Virtual Grid");gridPage.Controls.Add(grid);
        var actions=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=55,Padding=new Padding(6)};gridPage.Controls.Add(actions);
        var filter=new RTTextBox{PlaceholderText="Filter region or product",Width=220};var summary=new RTLabel();
        void Refresh(){source.ApplyQuery(o=>o.Region.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)||o.Product.Contains(filter.Text,StringComparison.OrdinalIgnoreCase));grid.RefreshRows();summary.Text=$"{source.RowCount:N0} rows | Total: {source.Summarize("Total",RTSummaryKind.Sum):N2}";}
        var apply=new RTButton{Text="Apply filter"};apply.Click+=(_,_)=>Refresh();
        var chooser=new RTButton{Text="Columns"};chooser.Click+=(_,_)=>grid.ShowColumnChooser(form);
        var export=new RTButton{Text="Export XLSX"};export.Click+=(_,_)=>{using var save=new SaveFileDialog{Filter="Excel workbook (*.xlsx)|*.xlsx",DefaultExt="xlsx",AddExtension=true};if(save.ShowDialog(form)!=DialogResult.OK)return;try{using var stream=File.Create(save.FileName);var visible=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).Select(c=>columns.Single(x=>x.Key==c.Name)).ToArray();RTGridExporter.WriteXlsx(stream,source,visible);}catch(Exception ex){RTMessageBox.Show(form,ex.Message,"Export failed",MessageBoxButtons.OK,MessageBoxIcon.Error);}};
        grid.ColumnHeaderMouseClick+=(_,e)=>{if(e.ColumnIndex<0)return;var key=grid.Columns[e.ColumnIndex].Name;source.ApplyQuery(o=>o.Region.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)||o.Product.Contains(filter.Text,StringComparison.OrdinalIgnoreCase), (a,b)=>key switch{"Id"=>a.Id.CompareTo(b.Id),"Date"=>a.Date.CompareTo(b.Date),"Total"=>a.Total.CompareTo(b.Total),"Region"=>StringComparer.Ordinal.Compare(a.Region,b.Region),_=>StringComparer.Ordinal.Compare(a.Product,b.Product)});grid.RefreshRows();};
        actions.Controls.AddRange(new Control[]{filter,apply,chooser,export,summary});Refresh();
        var tree=new RTTreeList{Dock=DockStyle.Fill};Page("Tree List").Controls.Add(tree);
        tree.SetNodes(new[]{new RTTreeNode("company",null,new Dictionary<string,object?>{{"Name","Company"}}),new RTTreeNode("dev","company",new Dictionary<string,object?>{{"Name","Development"}}),new RTTreeNode("web","dev",new Dictionary<string,object?>{{"Name","Web applications"}}),new RTTreeNode("support","company",new Dictionary<string,object?>{{"Name","Support"}})},new[]{new RTGridColumn("Name","Department",typeof(string),280)},"Name");tree.ExpandAll();
        var pivot=new RTPivotGrid{Dock=DockStyle.Fill};Page("Pivot Grid").Controls.Add(pivot);pivot.Bind(orders,o=>o.Region,o=>o.Product,o=>o.Total);
        ApplyTheme();try{Application.Run(form);}finally{RTThemeManager.Changed-=changed;form.Dispose();selectedFont?.Dispose();}
    }
}