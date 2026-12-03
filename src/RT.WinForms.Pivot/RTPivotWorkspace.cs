using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Grid;
namespace RT.WinForms.Pivot;

public class RTPivotWorkspace<T>:UserControl
{
    private readonly SplitContainer split=new(){Dock=DockStyle.Fill,Orientation=Orientation.Horizontal,SplitterDistance=430};
    private readonly RTPivotDesigner<T> designer=new(){Dock=DockStyle.Fill};
    private readonly RTGridControl detail=new(){Dock=DockStyle.Fill};
    private readonly RTLabel detailCaption=new(){Dock=DockStyle.Top,Height=28,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(8,0,0,0)};
    private readonly RTButton closeDetail=new(){Dock=DockStyle.Right,Width=80,Text="Close",VisualStyle=RTButtonStyle.Flat};
    private IReadOnlyDictionary<string,Func<T,object?>> detailSelectors=new Dictionary<string,Func<T,object?>>();
    private RTGridColumn[] detailColumns=Array.Empty<RTGridColumn>();
    private bool showDrillDown=true;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTPivotDesigner<T> Designer=>designer;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTPivotGrid Pivot=>designer.Pivot;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTGridControl DrillDownGrid=>detail;
    [Browsable(false)]public IReadOnlyList<RTFilter> Filters=>designer.Filters;
    [Browsable(false)]public int FilteredRowCount=>designer.FilteredRowCount;
    [DefaultValue(true)]public bool ShowDrillDownPanel{get=>showDrillDown;set{showDrillDown=value;split.Panel2Collapsed=!value;if(value&&detail.Source is null)split.Panel2Collapsed=true;}}
    [DefaultValue(180)]public int DrillDownHeight{get;set;}=180;
    public event EventHandler<RTPivotDrillDownEventArgs>? DrillDownOpened;

    public RTPivotWorkspace()
    {
        var detailHeader=new RTPanel{Dock=DockStyle.Top,Height=30};detailHeader.Controls.Add(detailCaption);detailHeader.Controls.Add(closeDetail);
        split.Panel1.Controls.Add(designer);split.Panel2.Controls.Add(detail);split.Panel2.Controls.Add(detailHeader);split.Panel2Collapsed=true;Controls.Add(split);
        designer.Pivot.DrillDownRequested+=OpenDrillDown;closeDetail.Click+=(_,_)=>split.Panel2Collapsed=true;
    }

    public void Bind(IReadOnlyList<T> rows,IEnumerable<RTPivotField<T>> pivotFields,IReadOnlyDictionary<string,Func<T,object?>> drillDownSelectors,IEnumerable<RTGridColumn> drillDownColumns)
    {
        detailSelectors=drillDownSelectors??throw new ArgumentNullException(nameof(drillDownSelectors));detailColumns=drillDownColumns?.ToArray()??throw new ArgumentNullException(nameof(drillDownColumns));
        foreach(var c in detailColumns)if(!detailSelectors.ContainsKey(c.Key))throw new ArgumentException("Missing drill-down selector: "+c.Key,nameof(drillDownSelectors));
        designer.Bind(rows,pivotFields);split.Panel2Collapsed=true;
    }
    public void SetCalculatedValues(IEnumerable<RTPivotCalculatedValue>? values)=>designer.SetCalculatedValues(values);
    public void SetFilters(IEnumerable<RTFilter>? filters)=>designer.SetFilters(filters);
    public void ClearFilters()=>designer.ClearFilters();
    public string CaptureLayout()=>designer.CaptureLayout();
    public void RestoreLayout(string json)=>designer.RestoreLayout(json);

    private void OpenDrillDown(object? sender,RTPivotDrillDownEventArgs e)
    {
        var rows=e.Records.OfType<T>().ToArray();var source=new RTMemoryGridSource<T>(rows,detailSelectors);
        detail.SetSource(source,detailColumns);detailCaption.Text=$"{e.RowKey} × {e.ColumnKey} — {rows.Length:N0} records";
        if(showDrillDown){split.Panel2Collapsed=false;split.SplitterDistance=Math.Max(120,Height-Math.Max(100,DrillDownHeight));}
        DrillDownOpened?.Invoke(this,e);
    }
}
