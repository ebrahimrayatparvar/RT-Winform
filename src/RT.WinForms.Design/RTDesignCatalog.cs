using System.Reflection;
using RT.WinForms.Charts;
using RT.WinForms.Controls;
using RT.WinForms.Grid;
using RT.WinForms.Navigation;
using RT.WinForms.Pivot;
using RT.WinForms.Scheduler;
using RT.WinForms.Spreadsheet;
using RT.WinForms.TreeList;
namespace RT.WinForms.Design;

public sealed record RTDesignComponent(string Category,string Name,Type Type,string Description,Size? PreferredSize=null,string? Documentation=null);

public static class RTDesignCatalog
{
    private static readonly Dictionary<Type,(string Category,string Description,Size? Size)> metadata=new()
    {
        [typeof(RTButton)]=("Buttons","Shaped themed button",new Size(140,40)),
        [typeof(RTDropDownButton)]=("Buttons","Dropdown button",new Size(150,40)),
        [typeof(RTSplitButton)]=("Buttons","Split action button",new Size(170,40)),
        [typeof(RTButtonGroup)]=("Buttons","Selectable button group",new Size(320,46)),
        [typeof(RTRoundedTextEdit)]=("Editors","Rounded text editor",new Size(240,36)),
        [typeof(RTButtonEdit)]=("Editors","Text editor with action button",new Size(260,36)),
        [typeof(RTMemoPopupEdit)]=("Editors","Popup memo editor",new Size(280,36)),
        [typeof(RTFilePathEdit)]=("Editors","File path picker editor",new Size(340,36)),
        [typeof(RTFolderPathEdit)]=("Editors","Folder path picker editor",new Size(340,36)),
        [typeof(RTRichTextEdit)]=("Editors","Rich text editor",new Size(440,240)),
        [typeof(RTCheckedListBox)]=("Editors","Checked list",new Size(260,220)),
        [typeof(RTComboEdit)]=("Editors","Searchable combo editor",new Size(240,36)),
        [typeof(RTImageComboBox)]=("Editors","Image and accent combo box",new Size(260,36)),
        [typeof(RTGridLookupEdit)]=("Editors","Searchable multi-column lookup editor",new Size(300,36)),
        [typeof(RTTimeSpanEdit)]=("Editors","Typed day/hour/minute/second duration editor",new Size(420,36)),
        [typeof(RTNumericEdit)]=("Editors","Rounded numeric editor",new Size(180,36)),
        [typeof(RTCurrencyEdit)]=("Editors","Currency editor",new Size(220,36)),
        [typeof(RTPercentEdit)]=("Editors","Percentage editor",new Size(190,36)),
        [typeof(RTDateTimeEdit)]=("Editors","Calendar-aware date and time editor",new Size(470,38)),
        [typeof(RTNullableDatePicker)]=("Editors","Nullable date picker",new Size(230,36)),
        [typeof(RTDatePicker)]=("Editors","Gregorian/Persian date picker",new Size(210,36)),
        [typeof(RTDateRangeEdit)]=("Editors","Date range editor",new Size(430,36)),
        [typeof(RTLookupEdit)]=("Editors","Search lookup",new Size(240,36)),
        [typeof(RTAsyncLookupEdit)]=("Editors","Remote async lookup",new Size(260,36)),
        [typeof(RTCheckedComboBox)]=("Editors","Multi-select lookup",new Size(250,36)),
        [typeof(RTTokenEdit)]=("Editors","Token editor",new Size(320,110)),
        [typeof(RTSearchBox)]=("Editors","Debounced search box",new Size(280,36)),
        [typeof(RTRangeTrackBar)]=("Editors","Two-thumb range selector",new Size(300,48)),
        [typeof(RTRatingControl)]=("Editors","Star rating",new Size(170,36)),
        [typeof(RTThemePicker)]=("Editors","Runtime skin density and accent selector",new Size(650,70)),
        [typeof(RTGridControl)]=("Data","Virtual data grid",new Size(620,300)),
        [typeof(RTEditableGridControl)]=("Data","Editable virtual grid",new Size(620,300)),
        [typeof(RTServerGridControl)]=("Data","Server-mode async paged grid",new Size(620,300)),
        [typeof(RTTreeList)]=("Data","Hierarchical virtual grid",new Size(620,300)),
        [typeof(RTPivotGrid)]=("Data","Pivot aggregation grid",new Size(620,300)),
        [typeof(RTChartControl)]=("Visualization","Category chart",new Size(620,320)),
        [typeof(RTSparklineControl)]=("Visualization","Lightweight sparkline",new Size(220,70)),
        [typeof(RTCircularGauge)]=("Visualization","Circular gauge",new Size(190,190)),
        [typeof(RTKpiCard)]=("Visualization","KPI dashboard card",new Size(280,170)),
        [typeof(RTXYChartControl)]=("Visualization","Numeric XY chart",new Size(620,320)),
        [typeof(RTStepProgress)]=("Visualization","Step progress",new Size(560,90)),
        [typeof(RTTimelineControl)]=("Visualization","Calendar-aware activity timeline",new Size(620,360)),
        [typeof(RTAvatar)]=("Visualization","Avatar and presence",new Size(64,64)),
        [typeof(RTChip)]=("Visualization","Checkable chip",new Size(120,32)),
        [typeof(RTProgressBar)]=("Visualization","Determinate/marquee progress",new Size(240,24)),
        [typeof(RTListView)]=("Data","Owner-drawn list view",new Size(500,280)),
        [typeof(RTVirtualListView)]=("Data","Virtual list view",new Size(520,300)),
        [typeof(RTDataPager)]=("Data","Reusable data pager",new Size(580,44)),
        [typeof(RTPropertyGrid)]=("Data","Themed property inspector",new Size(360,420)),
        [typeof(RTDataForm)]=("Data","Automatic model editor",new Size(480,360)),
        [typeof(RTCardPanel)]=("Containers","Card container",new Size(360,220)),
        [typeof(RTAccordion)]=("Containers","Accordion",new Size(380,280)),
        [typeof(RTLayoutControl)]=("Containers","Form layout",new Size(440,280)),
        [typeof(RTWizardControl)]=("Containers","Wizard",new Size(520,320)),
        [typeof(RTFlyoutPanel)]=("Containers","Animated flyout panel",new Size(320,300)),
        [typeof(RTDockPanel)]=("Containers","Docking surface",new Size(600,340)),
        [typeof(RTRibbonControl)]=("Navigation","Ribbon tabs and groups",new Size(680,150)),
        [typeof(RTSideBar)]=("Navigation","Side navigation",new Size(220,340)),
        [typeof(RTBreadcrumb)]=("Navigation","Breadcrumb",new Size(520,40)),
        [typeof(RTNavigationPane)]=("Navigation","Collapsible application navigation pane",new Size(620,360)),
        [typeof(RTTileView)]=("Navigation","Responsive dashboard tile view",new Size(620,320)),
        [typeof(RTKanbanBoard)]=("Data","Interactive Kanban board",new Size(760,420)),
        [typeof(RTSchedulerControl)]=("Data","Calendar-aware month week and day scheduler",new Size(760,460)),
        [typeof(RTSchedulerNavigator)]=("Navigation","Scheduler navigation toolbar",new Size(560,44)),
        [typeof(RTRecurrenceEdit)]=("Editors","Scheduler recurrence rule editor",new Size(520,260)),
        [typeof(RTSchedulerAppointmentEdit)]=("Editors","Scheduler appointment editor",new Size(640,560)),
        [typeof(RTSpreadsheetControl)]=("Data","Editable formula spreadsheet",new Size(720,420)),
        [typeof(RTWorkbookControl)]=("Data","Multi sheet spreadsheet workbook",new Size(760,460)),
        [typeof(RTSpreadsheetFindPanel)]=("Data","Spreadsheet find and replace panel",new Size(720,44)),
        [typeof(RTSpreadsheetFormatBar)]=("Data","Spreadsheet formatting toolbar",new Size(760,44)),
        [typeof(RTSpreadsheetValidationEdit)]=("Data","Spreadsheet data validation editor",new Size(620,420)),
        [typeof(RTSpreadsheetConditionalFormatEdit)]=("Data","Spreadsheet conditional format editor",new Size(620,420)),
        [typeof(RTSpreadsheetCommandBar)]=("Data","Spreadsheet structural command toolbar",new Size(860,44)),
        [typeof(RTWorkbookCommandBar)]=("Data","Workbook sheet and file command toolbar",new Size(900,44)),
        [typeof(RTGanttControl)]=("Data","Hierarchical gantt timeline",new Size(760,420)),
        [typeof(RTSchedulerAgendaView)]=("Data","Upcoming scheduler occurrence agenda",new Size(720,340))
    };

    private static readonly Lazy<IReadOnlyList<RTDesignComponent>> components=new(Build);
    public static IReadOnlyList<RTDesignComponent> Components=>components.Value;

    private static IReadOnlyList<RTDesignComponent> Build()
    {
        var assemblies=new[]{
            typeof(RTButton).Assembly,typeof(RTGridControl).Assembly,typeof(RTTreeList).Assembly,
            typeof(RTPivotGrid).Assembly,typeof(RTChartControl).Assembly,typeof(RTRibbonControl).Assembly,typeof(RTSchedulerControl).Assembly,typeof(RTSpreadsheetControl).Assembly
        }.Distinct().ToArray();
        var result=new List<RTDesignComponent>();
        foreach(var type in assemblies.SelectMany(SafeTypes).Where(IsCatalogControl).Distinct())
        {
            metadata.TryGetValue(type,out var meta);
            string category=meta.Category??InferCategory(type);
            string description=meta.Description??SplitName(type.Name);
            string doc=DocumentationFor(type);
            result.Add(new(category,type.Name,type,description,meta.Size,doc));
        }
        return result.OrderBy(x=>x.Category,StringComparer.Ordinal).ThenBy(x=>x.Name,StringComparer.Ordinal).ToArray();
    }
    private static IEnumerable<Type> SafeTypes(Assembly assembly){try{return assembly.GetExportedTypes();}catch(ReflectionTypeLoadException ex){return ex.Types.Where(x=>x is not null).Cast<Type>();}}
    private static bool IsCatalogControl(Type type)=>type.IsClass&&!type.IsAbstract&&!type.ContainsGenericParameters&&typeof(Control).IsAssignableFrom(type)&&type.Name.StartsWith("RT",StringComparison.Ordinal)&&type.GetConstructor(Type.EmptyTypes) is not null&&type.Name!=nameof(RTDateGridEditingControl);
    private static string InferCategory(Type type)
    {
        string n=type.Name;
        if(n.Contains("Grid",StringComparison.Ordinal)||n.Contains("Tree",StringComparison.Ordinal)||n.Contains("Pivot",StringComparison.Ordinal))return "Data";
        if(n.Contains("Chart",StringComparison.Ordinal)||n.Contains("Progress",StringComparison.Ordinal)||n.Contains("Avatar",StringComparison.Ordinal)||n.Contains("Badge",StringComparison.Ordinal))return "Visualization";
        if(n.Contains("Panel",StringComparison.Ordinal)||n.Contains("Layout",StringComparison.Ordinal)||n.Contains("Container",StringComparison.Ordinal)||n.Contains("Accordion",StringComparison.Ordinal)||n.Contains("Wizard",StringComparison.Ordinal))return "Containers";
        if(n.Contains("Ribbon",StringComparison.Ordinal)||n.Contains("SideBar",StringComparison.Ordinal)||n.Contains("Breadcrumb",StringComparison.Ordinal)||n.Contains("Menu",StringComparison.Ordinal)||n.Contains("ToolBar",StringComparison.Ordinal)||n.Contains("StatusBar",StringComparison.Ordinal))return "Navigation";
        if(n.Contains("Button",StringComparison.Ordinal))return "Buttons";
        return "Editors";
    }
    private static string DocumentationFor(Type type)=>type.Name switch
    {
        nameof(RTMemoPopupEdit) or nameof(RTFilePathEdit) or nameof(RTFolderPathEdit)=>"docs/components/RTButtonEdit.md",
        nameof(RTMultiSelectEdit)=>"docs/components/RTCheckedComboBox.md",
        nameof(RTSearchLookupEdit)=>"docs/components/RTLookupEdit.md",
        nameof(RTSchedulerNavigator)=>"docs/components/RTSchedulerControl.md",
        nameof(RTSchedulerAgendaView)=>"docs/components/RTSchedulerAgendaView.md",
        _=>"docs/components/"+type.Name+".md"
    };
    private static string SplitName(string name)=>System.Text.RegularExpressions.Regex.Replace(name[2..],"([a-z])([A-Z])","$1 $2");
    public static IEnumerable<RTDesignComponent> ByCategory(string category)=>Components.Where(x=>string.Equals(x.Category,category,StringComparison.OrdinalIgnoreCase));
    public static RTDesignComponent? Find(string name)=>Components.FirstOrDefault(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase)||x.Type.FullName==name);
}

public static class RTDesignPresets
{
    public static void ApplyStandardSize(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        var item=RTDesignCatalog.Components.FirstOrDefault(x=>x.Type==control.GetType());
        if(item?.PreferredSize is Size preferred){control.Size=preferred;return;}
        var metrics=RT.WinForms.Core.RTThemeManager.Profile.Metrics;
        if(control is RTButton)control.Size=new Size(140,metrics.ControlHeight+4);
        else if(control is TextBoxBase or ComboBox or NumericUpDown)control.Height=metrics.ControlHeight;
        else if(control is UserControl&&control.Height<metrics.ControlHeight)control.Height=metrics.ControlHeight;
    }
    public static void ApplyRtl(Control root,bool rtl)
    {
        ArgumentNullException.ThrowIfNull(root);root.RightToLeft=rtl?RightToLeft.Yes:RightToLeft.No;
        if(root is Form f)f.RightToLeftLayout=rtl;
        foreach(Control child in root.Controls)ApplyRtl(child,rtl);
    }
    public static void ApplyDensity(Control root,RT.WinForms.Core.RTDensity density)
    {
        ArgumentNullException.ThrowIfNull(root);
        var metrics=RT.WinForms.Core.RTThemeProfile.FromSkin(RT.WinForms.Core.RTSkin.ModernLight,density).Metrics;
        root.Padding=new Padding(metrics.Spacing);
        foreach(Control child in root.Controls){child.Margin=new Padding(Math.Max(2,metrics.Spacing/2));ApplyDensity(child,density);}
    }
}

public static class RTPreviewFactory
{
    public static Control Create(RTDesignComponent item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if(Activator.CreateInstance(item.Type) is not Control control)throw new InvalidOperationException("The selected type is not a Control.");
        control.Name="preview"+item.Name;RTDesignPresets.ApplyStandardSize(control);Configure(control);return control;
    }
    public static void Configure(Control control)
    {
        switch(control)
        {
            case RTDropDownButton d:d.Text="Options";break;
            case RTButton b:b.Text="RT Button";b.BadgeText="3";break;
            case RTRoundedTextEdit e:e.PlaceholderText="Type here…";e.Text="Sample text";break;
            case RTFilePathEdit fp:fp.Text=@"C:\Reports\sales.xlsx";break;
            case RTFolderPathEdit folder:folder.Text=@"C:\Reports";break;
            case RTButtonEdit be:be.Text="Editable value";break;
            case RTSearchBox s:s.Query="customer";break;
            case RTNumericEdit n:n.Minimum=0;n.Maximum=10000;n.DecimalPlaces=2;n.Value=1250.50m;break;
            case RTImageComboBox imageCombo:imageCombo.SetItems(new[]{new RTImageComboItem(1,"Critical",Accent:Color.IndianRed),new RTImageComboItem(2,"Normal",Accent:Color.SeaGreen),new RTImageComboItem(3,"Information",Accent:Color.RoyalBlue)});imageCombo.Value=2;break;
            case RTGridLookupEdit gridLookup:gridLookup.SetItems(new[]{new RTGridLookupItem(1,new Dictionary<string,object?>{{"Code","C-001"},{"Name","Alpha"},{"City","Berlin"}}),new RTGridLookupItem(2,new Dictionary<string,object?>{{"Code","C-002"},{"Name","Beta"},{"City","Munich"}})},new[]{new RTGridLookupColumn("Code","Code",90),new RTGridLookupColumn("Name","Name",140),new RTGridLookupColumn("City","City",120)});gridLookup.DisplayColumn="Name";gridLookup.Value=1;break;
            case RTTimeSpanEdit duration:duration.Value=TimeSpan.FromDays(2)+TimeSpan.FromHours(5)+TimeSpan.FromMinutes(30);break;
            case RTCurrencyEdit money:money.CurrencySymbol="$";money.Value=1250.50m;break;
            case RTPercentEdit percent:percent.Value=18.5m;break;
            case RTDateTimeEdit dateTime:dateTime.Value=DateTime.Today.AddHours(14).AddMinutes(35);break;
            case RTNullableDatePicker nullableDate:nullableDate.Value=DateTime.Today;break;
            case RTDatePicker d:d.Value=DateTime.Today;break;
            case RTDateRangeEdit r:r.StartDate=DateTime.Today;r.EndDate=DateTime.Today.AddDays(7);break;
            case RTRangeTrackBar r:r.Minimum=0;r.Maximum=100;r.SetRange(25,75);break;
            case RTRatingControl r:r.Value=4.5m;break;
            case RTThemePicker picker:picker.ApplyImmediately=false;break;
            case RTTileView tiles:tiles.SetItems(new[]{new RTTileItem("orders","Orders","1,240 open"),new RTTileItem("customers","Customers","Active accounts"),new RTTileItem("reports","Reports","Sales and inventory")});break;
            case RTKanbanBoard kanban:kanban.SetBoard(new[]{new RTKanbanColumn("todo","Backlog",5),new RTKanbanColumn("doing","In progress",3,Color.MediumPurple),new RTKanbanColumn("done","Done",0,Color.SeaGreen)},new[]{new RTKanbanItem("a","todo","Prepare API","Review endpoints",35),new RTKanbanItem("b","doing","Grid polish","Column manager",70),new RTKanbanItem("c","done","Theme engine","Completed",100)});break;
            case RTNavigationPane pane:pane.AddPage("home","Home",new RTLabel{Text="Navigation content",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});pane.AddPage("data","Data",new RTLabel{Text="Data content",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter});break;
            case RTSchedulerControl scheduler:
                scheduler.SetResources(new[]{new RTSchedulerResource("room-a","Room A",Color.RoyalBlue),new RTSchedulerResource("room-b","Room B",Color.MediumPurple)});
                scheduler.SetAppointments(new[]{new RTSchedulerAppointment("Planning",DateTime.Today.AddHours(9),DateTime.Today.AddHours(10),Color.RoyalBlue,recurrence:new RTRecurrenceRule(RTRecurrenceFrequency.Daily,Count:5),resourceKey:"room-a"),new RTSchedulerAppointment("Review",DateTime.Today.AddDays(1).AddHours(13),DateTime.Today.AddDays(1).AddHours(14).AddMinutes(30),Color.MediumPurple,resourceKey:"room-b")});
                break;
            case RTRecurrenceEdit recurrence:recurrence.Value=new RTRecurrenceRule(RTRecurrenceFrequency.Weekly,1,Count:8,DaysOfWeek:new[]{DayOfWeek.Saturday,DayOfWeek.Monday});break;
            case RTSchedulerAppointmentEdit appointment:
                appointment.SetResources(new[]{new RTSchedulerResource("room-a","Room A",Color.RoyalBlue),new RTSchedulerResource("room-b","Room B",Color.MediumPurple)});
                appointment.Value=new RTSchedulerAppointment("Planning",DateTime.Today.AddHours(9),DateTime.Today.AddHours(10),Color.RoyalBlue,"Room A",resourceKey:"room-a");
                break;
            case RTSpreadsheetControl sheet:
                sheet.SetCell(0,0,"Item");sheet.SetCell(0,1,"Qty");sheet.SetCell(0,2,"Price");sheet.SetCell(0,3,"Total");
                sheet.SetCell(1,0,"Widget");sheet.SetCell(1,1,3m);sheet.SetCell(1,2,12.5m);sheet.SetCell(1,3,"=B2*C2");
                sheet.SetCell(2,0,"Total");sheet.SetCell(2,3,"=SUM(D2:D2)");
                break;
            case RTWorkbookControl book:
                var active=book.ActiveSheet?.Spreadsheet;if(active is not null){active.SetCell(0,0,"Revenue");active.SetCell(0,1,1200m);active.SetCell(1,0,"Costs");active.SetCell(1,1,700m);active.SetCell(2,0,"Profit");active.SetCell(2,1,"=B1-B2");}
                break;
            case RTGanttControl gantt:
                gantt.SetTasks(new[]{new RTGanttTask("release","Release",DateTime.Today,DateTime.Today.AddDays(14),40),new RTGanttTask("api","Backend",DateTime.Today,DateTime.Today.AddDays(7),70,"release"),new RTGanttTask("ui","UI",DateTime.Today.AddDays(4),DateTime.Today.AddDays(12),45,"release")},new[]{new RTGanttDependency("api","ui")});break;
            case RTStepProgress s:s.SetSteps(new[]{new RTStepItem("Account"),new RTStepItem("Address"),new RTStepItem("Review"),new RTStepItem("Done")});s.CurrentStep=2;break;
            case RTTimelineControl timeline:timeline.SetItems(new[]{new RTTimelineItem("a",DateTime.Now,"Created","Request created"),new RTTimelineItem("b",DateTime.Now.AddHours(-2),"Approved","Manager approved",Color.SeaGreen),new RTTimelineItem("c",DateTime.Now.AddDays(-1),"Submitted","Initial submission",Color.MediumPurple)});break;
            case RTAvatar av:av.Initials="ER";av.Status=RTAvatarStatus.Online;break;
            case RTChip chip:chip.Text="Active";chip.Checkable=true;chip.Checked=true;chip.ShowCloseButton=true;break;
            case RTProgressBar p:p.Value=68;p.ShowText=true;break;
            case RTChartControl chart:
                chart.Title="Revenue";chart.XAxisTitle="Month";chart.YAxisTitle="Value";
                chart.SetSeries(new[]{new RTChartSeries("Revenue",new[]{new RTChartPoint("Jan",120),new RTChartPoint("Feb",180),new RTChartPoint("Mar",145),new RTChartPoint("Apr",230)})});break;
            case RTXYChartControl xy:
                xy.Title="Telemetry";xy.XAxisTitle="Time";xy.YAxisTitle="Value";
                xy.SetSeries(new[]{new RTXYSeries("Sensor",Enumerable.Range(0,20).Select(i=>new RTXYPoint(i,Math.Sin(i/3d)*10+20)).ToArray())});break;
            case RTTreeList tree:
                tree.SetNodes(new[]{new RTTreeNode("root",null,new Dictionary<string,object?>{{"Name","Company"}}),new RTTreeNode("dev","root",new Dictionary<string,object?>{{"Name","Development"}}),new RTTreeNode("web","dev",new Dictionary<string,object?>{{"Name","Web"}}),new RTTreeNode("ops","root",new Dictionary<string,object?>{{"Name","Operations"}})},new[]{new RTGridColumn("Name","Department",typeof(string),260)},"Name");tree.ExpandAll();break;
            case RTPivotGrid pivot:
                var rows=new[]{("North","A",120m),("North","B",80m),("South","A",160m),("South","B",95m)};pivot.Bind(rows,x=>x.Item1,x=>x.Item2,x=>x.Item3);break;
            case RTGridControl grid:
                var source=new PreviewGridSource();grid.SetSource(source,new[]{new RTGridColumn("Name","Name",typeof(string),180),new RTGridColumn("Status","Status",typeof(string),120),new RTGridColumn("Total","Total",typeof(decimal),120){Alignment=DataGridViewContentAlignment.MiddleRight}});break;
            case RTRibbonControl ribbon:
                var page=ribbon.AddPage("Home");var group=ribbon.AddGroup(page,"Actions");ribbon.AddCommand(group,"Save",()=>{});ribbon.AddCommand(group,"Refresh",()=>{});break;
            case RTSideBar side:
                side.AddItem("Dashboard",()=>{});side.AddItem("Orders",()=>{});side.AddItem("Settings",()=>{});break;
            case RTBreadcrumb crumb:
                crumb.SetPath(new[]{("Home",(Action?)null),("Customers",(Action?)null),("Details",(Action?)null)});break;
        }
    }
    private sealed class PreviewGridSource:IRTGridSource
    {
        private readonly (string Name,string Status,decimal Total)[] rows={("Alpha","Active",1250m),("Beta","Pending",890m),("Gamma","Active",2410m),("Delta","Disabled",430m)};
        public int RowCount=>rows.Length;
        public object? GetValue(int row,string column)=>column switch{"Name"=>rows[row].Name,"Status"=>rows[row].Status,"Total"=>rows[row].Total,_=>null};
    }
}
