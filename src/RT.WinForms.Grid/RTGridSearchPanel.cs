using System.ComponentModel;
using RT.WinForms.Controls;
namespace RT.WinForms.Grid;
public class RTGridSearchPanel:UserControl
{
    private readonly RTRoundedTextEdit search=new(){Dock=DockStyle.Fill,PlaceholderText="Find..."};
    private readonly RTButton next=new(){Dock=DockStyle.Right,Width=60,Text="Next",VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton previous=new(){Dock=DockStyle.Right,Width=70,Text="Previous",VisualStyle=RTButtonStyle.Outline};
    private readonly RTLabel status=new(){Dock=DockStyle.Right,Width=90,TextAlign=ContentAlignment.MiddleCenter};
    private RTGridControl? grid;private readonly List<(int Row,int Col)> matches=new();private int current=-1;
    [DefaultValue(true)]public bool SearchAllColumns{get;set;}=true;
    public RTGridSearchPanel(){Height=38;Controls.Add(search);Controls.Add(status);Controls.Add(next);Controls.Add(previous);search.TextChanged+=(_,_)=>Rebuild();next.Click+=(_,_)=>Move(1);previous.Click+=(_,_)=>Move(-1);}
    public void Attach(RTGridControl value){grid=value??throw new ArgumentNullException(nameof(value));Rebuild();}
    private void Rebuild()
    {
        matches.Clear();current=-1;if(grid?.Source is null||string.IsNullOrWhiteSpace(search.Text)){UpdateStatus();return;}string term=search.Text.Trim();
        var columns=grid.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible&&(SearchAllColumns||grid.CurrentCell is not null&&c.Index==grid.CurrentCell.ColumnIndex)).ToArray();
        for(int r=0;r<grid.Source.RowCount;r++)foreach(var c in columns){string text=Convert.ToString(grid.Source.GetValue(r,c.Name))??"";if(text.Contains(term,StringComparison.CurrentCultureIgnoreCase))matches.Add((r,c.Index));}
        if(matches.Count>0){current=0;SelectCurrent();}UpdateStatus();
    }
    private void Move(int delta){if(matches.Count==0)return;current=(current+delta+matches.Count)%matches.Count;SelectCurrent();UpdateStatus();}
    private void SelectCurrent(){if(grid is null||current<0)return;var m=matches[current];if(m.Row>=grid.RowCount||m.Col>=grid.ColumnCount)return;grid.CurrentCell=grid.Rows[m.Row].Cells[m.Col];grid.FirstDisplayedScrollingRowIndex=Math.Max(0,m.Row);}
    private void UpdateStatus()=>status.Text=matches.Count==0?"0 / 0":(current+1)+" / "+matches.Count;
}
