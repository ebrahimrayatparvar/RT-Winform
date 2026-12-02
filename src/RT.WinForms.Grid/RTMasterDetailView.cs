using System.ComponentModel;
namespace RT.WinForms.Grid;
public class RTMasterDetailView : UserControl
{
    private readonly SplitContainer split=new(){Dock=DockStyle.Fill,Orientation=Orientation.Horizontal};
    private readonly RTGridControl master=new(){Dock=DockStyle.Fill},detail=new(){Dock=DockStyle.Fill};
    private Func<int,IRTGridSource>? detailFactory;
    private RTGridColumn[] detailColumns=Array.Empty<RTGridColumn>();
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTGridControl Master=>master;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTGridControl Detail=>detail;
    public RTMasterDetailView(){split.Panel1.Controls.Add(master);split.Panel2.Controls.Add(detail);Controls.Add(split);master.SelectionChanged+=(_,_)=>RefreshDetail();}
    public void Bind(IRTGridSource source,IEnumerable<RTGridColumn> columns,Func<int,IRTGridSource> details,IEnumerable<RTGridColumn> detailDefinitions)
    {detailFactory=null;detailColumns=detailDefinitions.ToArray();master.SetSource(source,columns);detailFactory=details;RefreshDetail();}
    public void RefreshDetail(){if(detailFactory is null)return;int row=master.CurrentCell?.RowIndex??-1;if(row>=0)detail.SetSource(detailFactory(row),detailColumns);else detail.SetSource(new EmptySource(),detailColumns);}
    private sealed class EmptySource:IRTGridSource{public int RowCount=>0;public object? GetValue(int row,string column)=>throw new ArgumentOutOfRangeException(nameof(row));}
}