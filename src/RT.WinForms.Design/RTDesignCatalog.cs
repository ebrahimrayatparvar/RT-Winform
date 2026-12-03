using RT.WinForms.Charts;
using RT.WinForms.Controls;
using RT.WinForms.Grid;
using RT.WinForms.Navigation;
using RT.WinForms.Pivot;
using RT.WinForms.TreeList;
namespace RT.WinForms.Design;
public sealed record RTDesignComponent(string Category,string Name,Type Type,string Description);
public static class RTDesignCatalog
{
    public static IReadOnlyList<RTDesignComponent> Components{get;}=new RTDesignComponent[]
    {
        new("Editors",nameof(RTRoundedTextEdit),typeof(RTRoundedTextEdit),"Rounded text editor"),
        new("Editors",nameof(RTComboEdit),typeof(RTComboEdit),"Searchable combo editor"),
        new("Editors",nameof(RTNumericEdit),typeof(RTNumericEdit),"Rounded numeric editor"),
        new("Editors",nameof(RTDatePicker),typeof(RTDatePicker),"Gregorian/Persian date picker"),
        new("Editors",nameof(RTDateRangeEdit),typeof(RTDateRangeEdit),"Date range editor"),
        new("Editors",nameof(RTLookupEdit),typeof(RTLookupEdit),"Search lookup"),
        new("Editors",nameof(RTTokenEdit),typeof(RTTokenEdit),"Token editor"),
        new("Editors",nameof(RTSearchBox),typeof(RTSearchBox),"Debounced search box"),
        new("Editors",nameof(RTRangeTrackBar),typeof(RTRangeTrackBar),"Range selector"),
        new("Editors",nameof(RTRatingControl),typeof(RTRatingControl),"Star rating"),
        new("Visualization",nameof(RTStepProgress),typeof(RTStepProgress),"Step progress"),
        new("Visualization",nameof(RTAvatar),typeof(RTAvatar),"Avatar and presence"),
        new("Visualization",nameof(RTChip),typeof(RTChip),"Checkable chip"),
        new("Data",nameof(RTGridControl),typeof(RTGridControl),"Virtual data grid"),
        new("Data",nameof(RTTreeList),typeof(RTTreeList),"Hierarchical grid"),
        new("Data",nameof(RTPivotGrid),typeof(RTPivotGrid),"Pivot aggregation grid"),
        new("Visualization",nameof(RTChartControl),typeof(RTChartControl),"Chart control"),
        new("Containers",nameof(RTCardPanel),typeof(RTCardPanel),"Card container"),
        new("Containers",nameof(RTAccordion),typeof(RTAccordion),"Accordion"),
        new("Containers",nameof(RTLayoutControl),typeof(RTLayoutControl),"Form layout"),
        new("Containers",nameof(RTWizardControl),typeof(RTWizardControl),"Wizard"),
        new("Navigation",nameof(RTRibbonControl),typeof(RTRibbonControl),"Ribbon tabs"),
        new("Navigation",nameof(RTSideBar),typeof(RTSideBar),"Side navigation"),
        new("Navigation",nameof(RTBreadcrumb),typeof(RTBreadcrumb),"Breadcrumb")
    };
    public static IEnumerable<RTDesignComponent> ByCategory(string category)=>Components.Where(x=>string.Equals(x.Category,category,StringComparison.OrdinalIgnoreCase));
}
public static class RTDesignPresets
{
    public static void ApplyStandardSize(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        var metrics=RT.WinForms.Core.RTThemeManager.Profile.Metrics;
        if(control is RTButton)control.Size=new Size(140,metrics.ControlHeight+4);
        else if(control is TextBoxBase or ComboBox or NumericUpDown)control.Height=metrics.ControlHeight;
        else if(control is UserControl&&control.Height<metrics.ControlHeight)control.Height=metrics.ControlHeight;
    }
    public static void ApplyRtl(Control root,bool rtl)
    {
        ArgumentNullException.ThrowIfNull(root);root.RightToLeft=rtl?RightToLeft.Yes:RightToLeft.No;
        foreach(Control child in root.Controls)ApplyRtl(child,rtl);
    }
}
