namespace RT.WinForms.Controls;
// Hosts named content in five dock regions. Floating windows are not supported.
public class RTDockPanel:RTPanel
{
    private readonly Dictionary<DockStyle,RTPanel> regions=new();
    public RTPanel GetRegion(DockStyle region)
    {
        if(region==DockStyle.None)throw new ArgumentException("Choose a dock region.");
        if(regions.TryGetValue(region,out var panel))return panel;
        panel=new RTPanel{Dock=region,Width=220,Height=140};
        regions.Add(region,panel);Controls.Add(panel);
        if(regions.TryGetValue(DockStyle.Fill,out var fill))fill.SendToBack();
        return panel;
    }
}