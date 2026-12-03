using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public class RTGridNavigator:UserControl
{
    private readonly FlowLayoutPanel bar=new(){Dock=DockStyle.Fill,WrapContents=false};
    private readonly Label info=new(){AutoSize=false,Width=120,TextAlign=ContentAlignment.MiddleCenter};
    private DataGridView? grid;
    public RTGridNavigator(){Height=38;Controls.Add(bar);Add("⏮",()=>Move(0));Add("◀",()=>Move(Current-1));bar.Controls.Add(info);Add("▶",()=>Move(Current+1));Add("⏭",()=>Move((grid?.RowCount??1)-1));RTThemeManager.Changed+=Changed;Changed(null,EventArgs.Empty);}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public int Current=>grid?.CurrentCell?.RowIndex??-1;
    public void Attach(DataGridView value){if(grid is not null){grid.SelectionChanged-=SelectionChanged;grid.RowsAdded-=RowsChanged;grid.RowsRemoved-=RowsChanged;}grid=value??throw new ArgumentNullException(nameof(value));grid.SelectionChanged+=SelectionChanged;grid.RowsAdded+=RowsChanged;grid.RowsRemoved+=RowsChanged;RefreshInfo();}
    private void Add(string text,Action action){var b=new Button{Text=text,Width=42,Height=30};b.Click+=(_,_)=>action();bar.Controls.Add(b);}
    private void Move(int row){if(grid is null||grid.RowCount==0||grid.ColumnCount==0)return;row=Math.Clamp(row,0,grid.RowCount-1);grid.CurrentCell=grid.Rows[row].Cells[Math.Max(0,grid.CurrentCell?.ColumnIndex??0)];grid.FirstDisplayedScrollingRowIndex=row;}
    private void SelectionChanged(object? s,EventArgs e)=>RefreshInfo();
    private void RowsChanged(object? s,EventArgs e)=>RefreshInfo();
    private void RefreshInfo()=>info.Text=grid is null||grid.RowCount==0?"0 / 0":(Current+1).ToString("N0")+" / "+grid.RowCount.ToString("N0");
    private void Changed(object? s,EventArgs e){var t=RTThemeManager.Current;BackColor=bar.BackColor=info.BackColor=t.Surface;ForeColor=info.ForeColor=t.Text;}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=Changed;if(grid is not null){grid.SelectionChanged-=SelectionChanged;grid.RowsAdded-=RowsChanged;grid.RowsRemoved-=RowsChanged;}}base.Dispose(disposing);}
}