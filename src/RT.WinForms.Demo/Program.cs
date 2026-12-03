using RT.WinForms.Core;
using RT.WinForms.Controls;
using RT.WinForms.Grid;
using RT.WinForms.TreeList;
using RT.WinForms.Pivot;
using RT.WinForms.Export;
using RT.WinForms.Charts;
using RT.WinForms.Navigation;
using RT.WinForms.Printing;
using RT.WinForms.Scheduler;
using RT.WinForms.Spreadsheet;
using RT.WinForms.Design;

internal static class Program
{
    private sealed record Order(int Id,string Region,string Product,DateTime Date,decimal Total);
    private sealed class DemoPageProvider:IRTPageProvider
    {
        private readonly Order[] rows;
        public DemoPageProvider(Order[] rows)=>this.rows=rows;
        private static object? Value(Order row,string key)=>key switch{"Id"=>row.Id,"Region"=>row.Region,"Product"=>row.Product,"Date"=>row.Date,"Total"=>row.Total,_=>null};
        private List<Order> Query(IReadOnlyList<RTFilter> filters,IReadOnlyList<RTSort>? sorts=null)
        {
            var list=rows.Where(r=>filters.All(f=>RTGridQuery.Matches(Value(r,f.Column),f))).ToList();
            if(sorts is {Count:>0})list.Sort((a,b)=>{foreach(var s in sorts){int x=RTGridQuery.CompareValue(Value(a,s.Column),Value(b,s.Column));if(x!=0)return s.Descending?-x:x;}return a.Id.CompareTo(b.Id);});
            return list;
        }
        public async Task<int> CountAsync(IReadOnlyList<RTFilter> filters,CancellationToken cancellationToken){await Task.Delay(80,cancellationToken);return Query(filters).Count;}
        public async Task<IReadOnlyList<IReadOnlyDictionary<string,object?>>> ReadAsync(RTPageRequest request,CancellationToken cancellationToken)
        {
            await Task.Delay(120,cancellationToken);
            return Query(request.Filters,request.Sorts).Skip(request.Offset).Take(request.Count).Select(r=>(IReadOnlyDictionary<string,object?>)new Dictionary<string,object?>{{"Id",r.Id},{"Region",r.Region},{"Product",r.Product},{"Date",r.Date},{"Total",r.Total}}).ToArray();
        }
    }
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var form=new Form{Text="RT WinForms | Component Gallery",Width=1200,Height=760,AutoScaleMode=AutoScaleMode.Dpi,StartPosition=FormStartPosition.CenterScreen};
        var toolbar=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=62,Padding=new Padding(8)};
        var tabs=new RTTabControl{Dock=DockStyle.Fill,ShowCloseButtons=true,AllowTabReorder=true};
        form.Controls.Add(tabs);form.Controls.Add(toolbar);
        var skins=new RTComboBox{Width=170,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTSkin>()};
        skins.SelectedIndexChanged+=(_,_)=>{if(skins.SelectedItem is RTSkin skin)RTThemeManager.Apply(skin,RTThemeManager.Profile.Density);};
        var calendars=new RTComboBox{Width=140,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTCalendarKind>()};
        calendars.SelectedIndexChanged+=(_,_)=>{if(calendars.SelectedItem is RTCalendarKind kind)RTCalendar.Apply(kind);};
        var rtl=new RTToggleSwitch{Text="RTL",Width=100};rtl.CheckedChanged+=(_,_)=>{RTUiDirection.Apply(form,rtl.Checked);tabs.RightToLeftLayout=rtl.Checked;};
        var density=new RTComboBox{Width=130,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTDensity>()};density.SelectedIndexChanged+=(_,_)=>{if(skins.SelectedItem is RTSkin s&&density.SelectedItem is RTDensity den)RTThemeManager.Apply(s,den);};
        toolbar.Controls.AddRange(new Control[]{skins,density,calendars,rtl});
        TabPage Page(string title){var p=new TabPage(title);tabs.TabPages.Add(p);return p;}
        void ApplyTheme(){var t=RTThemeManager.Current;form.BackColor=t.Surface;form.ForeColor=t.Text;foreach(TabPage p in tabs.TabPages){p.BackColor=t.Surface;p.ForeColor=t.Text;}}
        EventHandler changed=(_,_)=>ApplyTheme();RTThemeManager.Changed+=changed;
        var gallery=new RTFlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(16)};
        Page("Buttons & Editors").Controls.Add(gallery);
        foreach(var shape in Enum.GetValues<RTButtonShape>())foreach(var style in Enum.GetValues<RTButtonStyle>())gallery.Controls.Add(new RTButton{Shape=shape,VisualStyle=style,Text=shape==RTButtonShape.Circle?"✓":shape+" / "+style,Size=shape==RTButtonShape.Circle?new Size(48,48):new Size(155,42)});
        var searchBox=new RTSearchBox{Width=240};var range=new RTRangeTrackBar{Width=280};var rating=new RTRatingControl{Value=4.5m};var steps=new RTStepProgress{Width=520};steps.SetSteps(new[]{new RTStepItem("Account"),new RTStepItem("Address"),new RTStepItem("Review"),new RTStepItem("Done")});steps.CurrentStep=2;
        gallery.Controls.AddRange(new Control[]{new RTTextBox{PlaceholderText="Search...",Width=220},searchBox,new RTMemoEdit{Text="Multiline editor",Width=220,Height=80},new RTDateEdit{Value=DateTime.Today,Width=150},new RTSpinEdit{Maximum=1000000,DecimalPlaces=2,Value=125.50m,Width=150},new RTCheckBox{Text="Check option",Checked=true},new RTRadioButton{Text="Radio option"},new RTToggleSwitch{Text="Enabled",Checked=true},new RTProgressBar{Value=65,ShowText=true},new RTTrackBar{Maximum=100,Value=65},range,rating,steps,new RTAvatar{Initials="ER",Status=RTAvatarStatus.Online},new RTChip{Text="Active",Checkable=true,Checked=true,ShowCloseButton=true}});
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
        var serverGrid=new RTServerGridControl{Dock=DockStyle.Fill};
        var serverPage=Page("Server Grid");serverPage.Controls.Add(serverGrid);
        serverGrid.QueryFailed+=(_,ex)=>RTMessageBox.Show(form,ex.Message,"Server Grid",MessageBoxButtons.OK,MessageBoxIcon.Error);
        form.Shown+=async(_,_)=>{try{await serverGrid.BindProviderAsync(new DemoPageProvider(orders),columns,pageSize:200,maxPages:12);}catch(Exception ex){RTMessageBox.Show(form,ex.Message,"Server Grid",MessageBoxButtons.OK,MessageBoxIcon.Error);}};
        var gridPage=Page("Virtual Grid");gridPage.Controls.Add(grid);
        var actions=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=55,Padding=new Padding(6)};gridPage.Controls.Add(actions);
        var filter=new RTTextBox{PlaceholderText="Filter region or product",Width=220};var summary=new RTLabel();
        void Refresh(){source.ApplyQuery(o=>o.Region.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)||o.Product.Contains(filter.Text,StringComparison.OrdinalIgnoreCase));grid.RefreshRows();summary.Text=$"{source.RowCount:N0} rows | Total: {source.Summarize("Total",RTSummaryKind.Sum):N2}";}
        var apply=new RTButton{Text="Apply filter"};apply.Click+=(_,_)=>Refresh();
        var chooser=new RTButton{Text="Columns"};chooser.Click+=(_,_)=>grid.ShowColumnManager(form);
        var export=new RTButton{Text="Export XLSX"};export.Click+=(_,_)=>{using var save=new SaveFileDialog{Filter="Excel workbook (*.xlsx)|*.xlsx",DefaultExt="xlsx",AddExtension=true};if(save.ShowDialog(form)!=DialogResult.OK)return;try{using var stream=File.Create(save.FileName);var visible=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).Select(c=>columns.Single(x=>x.Key==c.Name)).ToArray();RTGridExporter.WriteXlsx(stream,source,visible);}catch(Exception ex){RTMessageBox.Show(form,ex.Message,"Export failed",MessageBoxButtons.OK,MessageBoxIcon.Error);}};
        var pdf=new RTButton{Text="Export PDF"};pdf.Click+=(_,_)=>{using var save=new SaveFileDialog{Filter="PDF document (*.pdf)|*.pdf",DefaultExt="pdf",AddExtension=true};if(save.ShowDialog(form)!=DialogResult.OK)return;using var stream=File.Create(save.FileName);var visible=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).Select(c=>columns.Single(x=>x.Key==c.Name)).ToArray();RTPdfExporter.WritePdf(stream,source,visible,new RTPdfExportOptions("Orders",form.RightToLeft==RightToLeft.Yes));};
        var rasterPdf=new RTButton{Text="Raster PDF"};rasterPdf.Click+=(_,_)=>{using var save=new SaveFileDialog{Filter="PDF document (*.pdf)|*.pdf",DefaultExt="pdf",AddExtension=true};if(save.ShowDialog(form)!=DialogResult.OK)return;var visible=grid.Columns.Cast<DataGridViewColumn>().Where(x=>x.Visible).OrderBy(x=>x.DisplayIndex).Select(x=>columns.Single(c=>c.Key==x.Name)).ToArray();RTPdfGridExporter.WritePdf(save.FileName,source,visible,new RTRasterPdfExportOptions(Title:"Orders",RightToLeft:form.RightToLeft==RightToLeft.Yes));};
        grid.ColumnHeaderMouseClick+=(_,e)=>{if(e.ColumnIndex<0)return;var key=grid.Columns[e.ColumnIndex].Name;source.ApplyQuery(o=>o.Region.Contains(filter.Text,StringComparison.OrdinalIgnoreCase)||o.Product.Contains(filter.Text,StringComparison.OrdinalIgnoreCase), (a,b)=>key switch{"Id"=>a.Id.CompareTo(b.Id),"Date"=>a.Date.CompareTo(b.Date),"Total"=>a.Total.CompareTo(b.Total),"Region"=>StringComparer.Ordinal.Compare(a.Region,b.Region),_=>StringComparer.Ordinal.Compare(a.Product,b.Product)});grid.RefreshRows();};
        actions.Controls.AddRange(new Control[]{filter,apply,chooser,export,pdf,rasterPdf,summary});Refresh();
        var tree=new RTTreeList{Dock=DockStyle.Fill};Page("Tree List").Controls.Add(tree);
        tree.SetNodes(new[]{new RTTreeNode("company",null,new Dictionary<string,object?>{{"Name","Company"}}),new RTTreeNode("dev","company",new Dictionary<string,object?>{{"Name","Development"}}),new RTTreeNode("web","dev",new Dictionary<string,object?>{{"Name","Web applications"}}),new RTTreeNode("support","company",new Dictionary<string,object?>{{"Name","Support"}})},new[]{new RTGridColumn("Name","Department",typeof(string),280)},"Name");tree.ExpandAll();
        var pivotDesigner=new RTPivotDesigner<Order>{Dock=DockStyle.Fill};Page("Pivot Grid").Controls.Add(pivotDesigner);pivotDesigner.Bind(orders,new[]{
            new RTPivotField<Order>("region","Region",typeof(string),o=>o.Region),new RTPivotField<Order>("product","Product",typeof(string),o=>o.Product),
            new RTPivotField<Order>("date","Date",typeof(DateTime),o=>o.Date),new RTPivotField<Order>("total","Total",typeof(decimal),o=>o.Total),new RTPivotField<Order>("id","Count",typeof(int),o=>o.Id)});
        var editors=new RTFlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(12),AutoScroll=true};
        Page("Advanced Editors").Controls.Add(editors);
        var lookup=new RTLookupEdit{Width=240};lookup.SetItems(new[]{new RTLookupItem(1,"Hardware"),new RTLookupItem(2,"Software")});lookup.Value=1;
        var comboEdit=new RTComboEdit{Width=220};comboEdit.SetItems(new[]{new RTComboItem(1,"Hardware"),new RTComboItem(2,"Software"),new RTComboItem(3,"Services")});
        var checkedCombo=new RTCheckedComboBox{Width=240};checkedCombo.SetItems(new[]{new RTLookupItem(1,"North"),new RTLookupItem(2,"South"),new RTLookupItem(3,"East"),new RTLookupItem(4,"West")});
        var tokens=new RTTokenEdit{Width=300};tokens.AddToken("WinForms");tokens.AddToken(".NET");
        editors.Controls.AddRange(new Control[]{new RTThemePicker{ApplyImmediately=true},new RTButtonEdit{Text="Action editor",Width=240},new RTMemoPopupEdit{Text="Long memo text",Width=260},new RTFilePathEdit{Width=300},new RTFolderPathEdit{Width=300},new RTRoundedTextEdit{PlaceholderText="Rounded text",Width=220},new RTNumericEdit{Width=180,Maximum=1000000,DecimalPlaces=2,Value=125.50m},new RTCurrencyEdit{Width=220,CurrencySymbol="$",Value=1250.50m},new RTPercentEdit{Width=190,Value=18.5m},new RTDateTimeEdit{Width=470,Value=DateTime.Now},new RTNullableDatePicker{Width=230,Value=DateTime.Today},comboEdit,checkedCombo,tokens,lookup,new RTDatePicker{Value=DateTime.Today,Width=200},new RTDateRangeEdit{StartDate=DateTime.Today,EndDate=DateTime.Today.AddDays(7),Width=420},new RTColorEdit{Width=180},new RTFontEdit{Width=200},new RTTimeEdit{Width=120},new RTPasswordEdit{Width=220},new RTCalendarControl(),new RTSvgPictureBox{Svg="<svg viewBox='0 0 24 24'><path d='M4 12 L9 17 L20 6'/></svg>"},new RTButton{Text="Notifications",BadgeText="12",GradientEnd=Color.RoyalBlue},new RTButton{Text="Loading",Loading=true}});
        var advanced=new RTGridView<Order>{Dock=DockStyle.Fill};
        advanced.Bind(orders,new Dictionary<string,Func<Order,object?>>{{"Id",o=>o.Id},{"Region",o=>o.Region},{"Product",o=>o.Product},{"Date",o=>o.Date},{"Total",o=>o.Total}},columns);
        advanced.ShowAutoFilterRow=true;advanced.SetGroups(new[]{"Region","Product"});advanced.SetSummary("Total",RTSummaryKind.Sum);advanced.AddConditionalRule(new RTConditionalRule("Total",v=>v is decimal d&&d>=900,Color.DarkGreen,Color.Honeydew));
        var advancedPage=Page("Advanced Grid");advancedPage.Controls.Add(advanced);var selection=new RTGridSelectionSummary{Dock=DockStyle.Bottom};selection.Attach(advanced.Grid);advancedPage.Controls.Add(selection);
        
        // Use an independent source so filtering the other tab cannot invalidate row indices.
        var independent=new RTMemoryGridSource<Order>(orders,new Dictionary<string,Func<Order,object?>>{{"Id",o=>o.Id},{"Region",o=>o.Region},{"Product",o=>o.Product},{"Date",o=>o.Date},{"Total",o=>o.Total}});
        var grouped=new RTNestedGridSource(independent,new[]{"Region","Product"},"Region",new[]{new RTGroupSummary("Total",RTSummaryKind.Sum)});
        var nested=new RTGridControl{Dock=DockStyle.Fill};nested.SetSource(grouped,columns);nested.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0&&grouped.IsGroupRow(e.RowIndex)){grouped.Toggle(e.RowIndex);nested.RefreshRows();}};Page("Nested Groups").Controls.Add(nested);
        var chart=new RTChartControl{Dock=DockStyle.Fill,Title="Revenue vs Cost",XAxisTitle="Month",YAxisTitle="Value",ShowPointValues=true};chart.SetSeries(new[]{
            new RTChartSeries("Revenue",new[]{new RTChartPoint("Jan",120),new RTChartPoint("Feb",180),new RTChartPoint("Mar",95),new RTChartPoint("Apr",240)}),
            new RTChartSeries("Cost",new[]{new RTChartPoint("Jan",80),new RTChartPoint("Feb",110),new RTChartPoint("Mar",70),new RTChartPoint("Apr",140)},Color.IndianRed)
        });
        var chartPage=Page("Charts");chartPage.Controls.Add(chart);var chartTools=new RTChartToolBar{Dock=DockStyle.Top};chartTools.Attach(chart);chartPage.Controls.Add(chartTools);var chartKind=new RTComboBox{Dock=DockStyle.Top,DataSource=Enum.GetValues<RTChartKind>()};chartKind.SelectedIndexChanged+=(_,_)=>{if(chartKind.SelectedItem is RTChartKind kind)chart.Kind=kind;};chartPage.Controls.Add(chartKind);
        var navigation=Page("Navigation");var ribbon=new RTRibbonControl();var ribbonPage=ribbon.AddPage("Home");var commands=new RTCommandRegistry();
        void OpenPalette()=>RTCommandPalette.Show(form,commands.Commands);
        commands.Register(new RTCommand("print.preview","Print preview","Document",()=>{using var doc=new RTGridPrintDocument(independent,columns);doc.ShowPreview(form);},Keys.Control|Keys.P));
        commands.Register(new RTCommand("command.palette","Command palette","Navigation",OpenPalette,Keys.Control|Keys.Shift|Keys.P));
        ribbon.AddCommand(ribbonPage,"Preview",()=>commands.Commands.First(x=>x.Id=="print.preview").Execute(),Keys.Control|Keys.P);ribbon.AddCommand(ribbonPage,"Commands",OpenPalette,Keys.Control|Keys.Shift|Keys.P);navigation.Controls.Add(ribbon);
        var side=new RTSideBar{Dock=DockStyle.Left};side.AddItem("Editors",()=>tabs.SelectedIndex=0);side.AddItem("Grid",()=>tabs.SelectedIndex=2);side.AddItem("Charts",()=>tabs.SelectedTab=chartPage);side.SelectedIndex=0;navigation.Controls.Add(side);
        var ganttPage=Page("Gantt");var gantt=new RTGanttControl{Dock=DockStyle.Fill,Scale=RTGanttScale.Week};gantt.SetTasks(new[]{new RTGanttTask("release","Release 1.0",DateTime.Today,DateTime.Today.AddDays(18),35),new RTGanttTask("backend","Backend",DateTime.Today,DateTime.Today.AddDays(8),70,"release"),new RTGanttTask("ui","UI polish",DateTime.Today.AddDays(4),DateTime.Today.AddDays(14),45,"release"),new RTGanttTask("deploy","Deployment",DateTime.Today.AddDays(15),DateTime.Today.AddDays(17),10,"release")},new[]{new RTGanttDependency("backend","ui"),new RTGanttDependency("ui","deploy")});ganttPage.Controls.Add(gantt);
        var spreadsheetPage=Page("Spreadsheet");var workbook=new RTWorkbookControl{Dock=DockStyle.Fill};var workbookCommands=new RTWorkbookCommandBar{Dock=DockStyle.Top};workbookCommands.Attach(workbook);var spreadsheetFind=new RTSpreadsheetFindPanel{Dock=DockStyle.Top};var spreadsheetFormat=new RTSpreadsheetFormatBar{Dock=DockStyle.Top};var spreadsheetCommands=new RTSpreadsheetCommandBar{Dock=DockStyle.Top};spreadsheetFind.Attach(workbook.ActiveSheet!.Spreadsheet);spreadsheetFormat.Attach(workbook.ActiveSheet!.Spreadsheet);spreadsheetCommands.Attach(workbook.ActiveSheet!.Spreadsheet);workbook.ActiveSheetChanged+=(_,_)=>{if(workbook.ActiveSheet is not null){spreadsheetFind.Attach(workbook.ActiveSheet.Spreadsheet);spreadsheetFormat.Attach(workbook.ActiveSheet.Spreadsheet);spreadsheetCommands.Attach(workbook.ActiveSheet.Spreadsheet);}};spreadsheetPage.Controls.Add(workbook);spreadsheetPage.Controls.Add(spreadsheetFind);spreadsheetPage.Controls.Add(spreadsheetFormat);spreadsheetPage.Controls.Add(spreadsheetCommands);spreadsheetPage.Controls.Add(workbookCommands);var sheet=workbook.ActiveSheet!.Spreadsheet;sheet.SetCell(0,0,"Item");sheet.SetCell(0,1,"Qty");sheet.SetCell(0,2,"Price");sheet.SetCell(0,3,"Total");sheet.SetCell(0,4,"Status");sheet.SetCell(1,0,"Frame A");sheet.SetCell(1,1,3m);sheet.SetCell(1,2,125.50m);sheet.SetCell(1,3,"=B2*C2");sheet.SetCell(1,4,"=IF(D2>300,\"High\",\"Normal\")");sheet.SetCell(2,0,"Frame B");sheet.SetCell(2,1,2m);sheet.SetCell(2,2,210m);sheet.SetCell(2,3,"=B3*C3");sheet.SetCell(2,4,DateTime.Today);sheet.SetCell(4,2,"Grand Total");sheet.SetCell(4,3,"=SUM(D2:D3)");sheet.SetCell(5,2,"Average");sheet.SetCell(5,3,"=AVERAGE(D2:D3)");sheet.SetCellStyle(0,0,new RTSpreadsheetCellStyle(Bold:true,BackColorArgb:Color.Lavender.ToArgb()));sheet.SetCellStyle(0,1,new RTSpreadsheetCellStyle(Bold:true,BackColorArgb:Color.Lavender.ToArgb()));sheet.SetCellStyle(0,2,new RTSpreadsheetCellStyle(Bold:true,BackColorArgb:Color.Lavender.ToArgb()));sheet.SetCellStyle(0,3,new RTSpreadsheetCellStyle(Bold:true,BackColorArgb:Color.Lavender.ToArgb()));sheet.SetCellStyle(0,4,new RTSpreadsheetCellStyle(Bold:true,BackColorArgb:Color.Lavender.ToArgb()));workbook.AddSheet("Summary").Spreadsheet.SetCell(0,0,"Second sheet");workbook.SelectSheet("Sheet1");
        var schedulerPage=Page("Scheduler");var schedulerHost=new RTPanel{Dock=DockStyle.Fill};var scheduler=new RTSchedulerControl{Dock=DockStyle.Fill,DisplayDate=DateTime.Today};var schedulerNav=new RTSchedulerNavigator{Dock=DockStyle.Top};schedulerNav.Attach(scheduler);var recurrenceEdit=new RTRecurrenceEdit{Dock=DockStyle.Right,Width=420};recurrenceEdit.Value=new RTRecurrenceRule(RTRecurrenceFrequency.Weekly,1,Count:8,DaysOfWeek:new[]{DayOfWeek.Saturday,DayOfWeek.Monday});scheduler.SetResources(new[]{new RTSchedulerResource("room-a","Room A",Color.RoyalBlue),new RTSchedulerResource("room-b","Room B",Color.MediumPurple)});scheduler.SetAppointments(new[]{new RTSchedulerAppointment("Daily planning",DateTime.Today.AddHours(9),DateTime.Today.AddHours(10),Color.RoyalBlue,"Room A",recurrence:new RTRecurrenceRule(RTRecurrenceFrequency.Daily,Count:5),resourceKey:"room-a"),new RTSchedulerAppointment("Customer review",DateTime.Today.AddHours(13),DateTime.Today.AddHours(14).AddMinutes(30),Color.MediumPurple,resourceKey:"room-b"),new RTSchedulerAppointment("Weekly sync",DateTime.Today.AddHours(16),DateTime.Today.AddHours(17),Color.SeaGreen,recurrence:new RTRecurrenceRule(RTRecurrenceFrequency.Weekly,Count:4),resourceKey:"room-a")});scheduler.AppointmentActivated+=(_,e)=>{if(RTSchedulerAppointmentDialog.TryEdit(form,e.Appointment,scheduler.Resources,out var edited))scheduler.UpdateAppointment(edited);};
        scheduler.DateActivated+=(_,e)=>{var draft=new RTSchedulerAppointment("New appointment",e.Date.AddHours(9),e.Date.AddHours(10));if(RTSchedulerAppointmentDialog.TryEdit(form,draft,scheduler.Resources,out var created))scheduler.AddAppointment(created);};
        schedulerHost.Controls.Add(scheduler);schedulerHost.Controls.Add(recurrenceEdit);schedulerHost.Controls.Add(schedulerNav);schedulerPage.Controls.Add(schedulerHost);
        var agendaPage=Page("Agenda");var agenda=new RTSchedulerAgendaView{Dock=DockStyle.Fill,Days=45};agenda.Attach(scheduler);agendaPage.Controls.Add(agenda);
        var kanbanPage=Page("Kanban");var kanban=new RTKanbanBoard{Dock=DockStyle.Fill,Padding=new Padding(8)};kanban.SetBoard(new[]{new RTKanbanColumn("todo","Backlog",5,Color.SlateGray),new RTKanbanColumn("doing","In progress",3,Color.MediumPurple),new RTKanbanColumn("done","Done",0,Color.SeaGreen)},new[]{new RTKanbanItem("api","todo","API cleanup","Refactor endpoints",35),new RTKanbanItem("grid","doing","Grid polishing","Column manager + styles",70),new RTKanbanItem("docs","doing","Documentation","Persian + English",55),new RTKanbanItem("theme","done","Theme engine","Completed",100)});kanbanPage.Controls.Add(kanban);
        var timelinePage=Page("Timeline");var timeline=new RTTimelineControl{Dock=DockStyle.Fill,Padding=new Padding(12)};timeline.SetItems(new[]{new RTTimelineItem("created",DateTime.Now.AddDays(-2),"Request created","Initial submission",Color.MediumPurple),new RTTimelineItem("paid",DateTime.Now.AddDays(-1),"Payment received","Transaction confirmed",Color.SeaGreen),new RTTimelineItem("approved",DateTime.Now,"Order approved","Manager approval",Color.RoyalBlue)});timelinePage.Controls.Add(timeline);
        var tilesPage=Page("Tiles");var tiles=new RTTileView{Dock=DockStyle.Fill,Padding=new Padding(12)};tiles.SetItems(new[]{new RTTileItem("orders","Orders","1,240 open records"),new RTTileItem("customers","Customers","Active accounts"),new RTTileItem("reports","Reports","Sales and inventory"),new RTTileItem("settings","Settings","Application preferences")});tilesPage.Controls.Add(tiles);
        var navPanePage=Page("Navigation Pane");var navPane=new RTNavigationPane{Dock=DockStyle.Fill};navPane.AddPage("home","Home",new RTLabel{Text="Home page",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});navPane.AddPage("orders","Orders",new RTLabel{Text="Orders page",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});navPane.AddPage("reports","Reports",new RTLabel{Text="Reports page",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});navPanePage.Controls.Add(navPane);
        var documentsPage=Page("Documents");var documents=new RTDocumentManager{Dock=DockStyle.Fill};documentsPage.Controls.Add(documents);documents.Open("welcome","Welcome",()=>new RTCardPanel{Dock=DockStyle.Fill,Padding=new Padding(24),Controls={new RTLabel{Text="Single-instance tabbed document workspace",Dock=DockStyle.Top}}});documents.Open("orders","Orders",()=>{var g=new RTGridControl{Dock=DockStyle.Fill};g.SetSource(independent,columns);return g;});
        var bandedPage=Page("Banded Grid");var bandedGrid=new RTBandedGridControl{Dock=DockStyle.Fill};bandedGrid.SetSource(independent,columns);bandedGrid.SetBands(new[]{new RTGridBand("Identity",new[]{"Id","Region","Product"}),new RTGridBand("Order",new[]{"Date","Total"})});bandedPage.Controls.Add(bandedGrid);
        var catalogPage=Page("Component Catalog");var catalog=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true};catalog.Columns.Add("Category",150);catalog.Columns.Add("Component",220);catalog.Columns.Add("Description",420);foreach(var item in RTDesignCatalog.Components){var row=new ListViewItem(item.Category);row.SubItems.Add(item.Name);row.SubItems.Add(item.Description);catalog.Items.Add(row);}catalogPage.Controls.Add(catalog);
        ApplyTheme();try{Application.Run(form);}finally{RTThemeManager.Changed-=changed;form.Dispose();selectedFont?.Dispose();}
    }
}