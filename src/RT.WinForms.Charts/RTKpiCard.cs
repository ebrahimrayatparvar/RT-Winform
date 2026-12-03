using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;
namespace RT.WinForms.Charts;

public class RTKpiCard:RTCardPanel
{
    private readonly RTLabel title=new(){Dock=DockStyle.Top,Height=24};
    private readonly RTLabel value=new(){Dock=DockStyle.Top,Height=38,Font=new Font("Segoe UI",18,FontStyle.Bold)};
    private readonly RTLabel delta=new(){Dock=DockStyle.Top,Height=22};
    private readonly RTSparklineControl spark=new(){Dock=DockStyle.Fill};
    private bool positive=true;
    [DefaultValue("KPI")]public string Title{get=>title.Text;set=>title.Text=value??string.Empty;}
    [DefaultValue("0")]public string ValueText{get=>value.Text;set=>this.value.Text=value??string.Empty;}
    [DefaultValue("")]public string DeltaText{get=>delta.Text;set=>delta.Text=value??string.Empty;}
    [DefaultValue(true)]public bool DeltaPositive{get=>positive;set{positive=value;ApplyDeltaColor();}}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public RTSparklineControl Sparkline=>spark;
    public RTKpiCard(){Size=new Size(280,170);Padding=new Padding(16);Controls.Add(spark);Controls.Add(delta);Controls.Add(value);Controls.Add(title);Title="KPI";ValueText="0";RTThemeManager.Changed+=ThemeChanged;ApplyDeltaColor();}
    public void SetTrend(IEnumerable<double> values)=>spark.SetValues(values);
    private void ThemeChanged(object? s,EventArgs e)=>ApplyDeltaColor();
    private void ApplyDeltaColor(){delta.ForeColor=positive?RTThemeManager.Profile.Palette.Success:RTThemeManager.Profile.Palette.Danger;}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}