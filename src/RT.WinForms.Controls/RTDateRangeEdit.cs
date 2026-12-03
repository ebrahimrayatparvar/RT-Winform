using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTDateRangeEdit:UserControl
{
    private readonly RTDatePicker start=new(){Dock=DockStyle.Fill};
    private readonly RTDatePicker end=new(){Dock=DockStyle.Fill};
    public RTDateRangeEdit(){Height=36;var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));layout.Controls.Add(start,0,0);layout.Controls.Add(end,1,0);Controls.Add(layout);start.ValueChanged+=(_,_)=>RangeChanged?.Invoke(this,EventArgs.Empty);end.ValueChanged+=(_,_)=>RangeChanged?.Invoke(this,EventArgs.Empty);}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public DateTime? StartDate{get=>start.Value;set=>start.Value=value;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public DateTime? EndDate{get=>end.Value;set=>end.Value=value;}
    public event EventHandler? RangeChanged;
    public bool TryGetRange(out RTDateRange range){range=default;if(StartDate is not DateTime a||EndDate is not DateTime b||a.Date>b.Date||b.Date==DateTime.MaxValue.Date)return false;range=new RTDateRange(a.Date,b.Date.AddDays(1));return true;}
}