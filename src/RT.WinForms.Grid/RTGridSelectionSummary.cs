using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTSelectionSummary(int CellCount,int NumericCount,decimal Sum,decimal? Average,decimal? Minimum,decimal? Maximum);
public class RTGridSelectionSummary:Label
{
    private DataGridView? grid;
    [DefaultValue("Count: {0:N0} | Sum: {1:N2} | Avg: {2:N2} | Min: {3:N2} | Max: {4:N2}")]
    public string SummaryFormat{get;set;}="Count: {0:N0} | Sum: {1:N2} | Avg: {2:N2} | Min: {3:N2} | Max: {4:N2}";
    [DefaultValue(100000)]public int MaxSelectedCells{get;set;}=100000;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTSelectionSummary Current{get;private set;}=new(0,0,0,null,null,null);
    public RTGridSelectionSummary(){AutoSize=false;Height=26;TextAlign=ContentAlignment.MiddleLeft;RTThemeManager.Changed+=ThemeChanged;ApplyTheme();RefreshSummary();}
    public void Attach(DataGridView value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if(ReferenceEquals(grid,value))return;
        if(grid is not null)grid.SelectionChanged-=SelectionChanged;
        grid=value;grid.SelectionChanged+=SelectionChanged;RefreshSummary();
    }
    private void SelectionChanged(object? sender,EventArgs e)=>RefreshSummary();
    public void RefreshSummary()
    {
        if(grid is null){Current=new(0,0,0,null,null,null);Text="0 selected";return;}
        var cells=grid.SelectedCells.Cast<DataGridViewCell>().Take(Math.Max(1,MaxSelectedCells)).ToArray();
        decimal sum=0,min=0,max=0;int numeric=0;bool any=false;
        foreach(var cell in cells)
        {
            object? value=cell.Value;
            if(value is null||value==DBNull.Value||value is bool||value is char||value is DateTime||value is DateOnly)continue;
            try
            {
                decimal number=Convert.ToDecimal(value,CultureInfo.CurrentCulture);
                if(!any){min=max=number;any=true;}else{min=Math.Min(min,number);max=Math.Max(max,number);}
                sum+=number;numeric++;
            }
            catch(Exception ex)when(ex is FormatException or InvalidCastException or OverflowException){}
        }
        Current=new(cells.Length,numeric,sum,numeric==0?null:sum/numeric,any?min:null,any?max:null);
        Text=numeric==0?$"{cells.Length:N0} selected":string.Format(CultureInfo.CurrentCulture,SummaryFormat,cells.Length,sum,Current.Average,Current.Minimum,Current.Maximum);
    }
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;if(grid is not null)grid.SelectionChanged-=SelectionChanged;}base.Dispose(disposing);}
}