using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public class RTThemePicker:UserControl
{
    private readonly RTComboBox skin=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=150};
    private readonly RTComboBox density=new(){DropDownStyle=ComboBoxStyle.DropDownList,Width=130};
    private readonly RTButton accent=new(){Text="Accent",Width=90,VisualStyle=RTButtonStyle.Outline};
    private readonly RTCardPanel preview=new(){Width=160,Height=54,Padding=new Padding(8)};
    private readonly RTLabel previewText=new(){Text="Aa  Preview",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter};
    private bool syncing;

    [DefaultValue(true)]public bool ApplyImmediately{get;set;}=true;
    [Browsable(false)]public RTSkin SelectedSkin=>skin.SelectedItem is RTSkin value?value:RTSkin.ModernLight;
    [Browsable(false)]public RTDensity SelectedDensity=>density.SelectedItem is RTDensity value?value:RTDensity.Comfortable;

    public event EventHandler? SelectionChanged;

    public RTThemePicker()
    {
        AutoSize=true;AutoSizeMode=AutoSizeMode.GrowAndShrink;
        var flow=new RTFlowLayoutPanel{AutoSize=true,WrapContents=false,Padding=new Padding(4)};
        skin.DataSource=Enum.GetValues<RTSkin>();density.DataSource=Enum.GetValues<RTDensity>();
        preview.Controls.Add(previewText);
        flow.Controls.Add(new RTLabel{Text="Skin",AutoSize=true,Margin=new Padding(4,10,4,0)});
        flow.Controls.Add(skin);
        flow.Controls.Add(new RTLabel{Text="Density",AutoSize=true,Margin=new Padding(10,10,4,0)});
        flow.Controls.Add(density);flow.Controls.Add(accent);flow.Controls.Add(preview);Controls.Add(flow);
        skin.SelectedIndexChanged+=Changed;density.SelectedIndexChanged+=Changed;accent.Click+=(_,_)=>SelectAccent();
        RTThemeManager.Changed+=ThemeChanged;SyncFromTheme();
    }

    public void Select(RTSkin selectedSkin,RTDensity selectedDensity,bool apply=true)
    {
        syncing=true;try{skin.SelectedItem=selectedSkin;density.SelectedItem=selectedDensity;}finally{syncing=false;}
        if(apply)RTThemeManager.Apply(selectedSkin,selectedDensity);
        UpdatePreview();SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    private void Changed(object? sender,EventArgs e)
    {
        if(syncing)return;if(ApplyImmediately)RTThemeManager.Apply(SelectedSkin,SelectedDensity);UpdatePreview();SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    private void SelectAccent()
    {
        using var dialog=new ColorDialog{Color=RTThemeManager.Current.Accent,FullOpen=true};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;RTThemeManager.ApplyAccent(dialog.Color);UpdatePreview();SelectionChanged?.Invoke(this,EventArgs.Empty);
    }

    private void ThemeChanged(object? sender,EventArgs e){if(IsDisposed)return;SyncFromTheme();}

    private void SyncFromTheme()
    {
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        var p=RTThemeManager.Profile;preview.BackColor=p.Theme.Surface;preview.ForeColor=p.Theme.Text;previewText.BackColor=p.Theme.Surface;previewText.ForeColor=p.Theme.Text;preview.CornerRadius=p.Metrics.Radius;preview.Height=p.Metrics.ControlHeight+18;preview.Invalidate(true);
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}
