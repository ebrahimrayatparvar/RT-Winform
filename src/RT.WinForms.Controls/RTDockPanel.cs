namespace RT.WinForms.Controls;
public class RTDockPanel:RTPanel
{
    private readonly Dictionary<DockStyle,RTPanel> regions=new();
    private readonly Dictionary<Control,DockStyle> floatingOrigins=new();
    public RTPanel GetRegion(DockStyle region)
    {
        if(region==DockStyle.None)throw new ArgumentException("Choose a dock region.");
        if(regions.TryGetValue(region,out var panel))return panel;
        panel=new RTPanel{Dock=region,Width=220,Height=140};regions.Add(region,panel);Controls.Add(panel);if(regions.TryGetValue(DockStyle.Fill,out var fill))fill.SendToBack();return panel;
    }
    public void DockContent(Control content,DockStyle region)
    {
        ArgumentNullException.ThrowIfNull(content);var target=GetRegion(region);content.Parent=null;content.Dock=DockStyle.Fill;target.Controls.Add(content);floatingOrigins.Remove(content);
    }
    public Form Float(Control content,string title,Size? size=null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var origin=regions.FirstOrDefault(x=>ReferenceEquals(x.Value,content.Parent)).Key;if(origin==DockStyle.None)origin=DockStyle.Fill;
        floatingOrigins[content]=origin;content.Parent=null;content.Dock=DockStyle.Fill;
        var form=new Form{Text=title,StartPosition=FormStartPosition.CenterParent,Size=size??new Size(520,380)};form.Controls.Add(content);
        form.FormClosing+=(_,_)=>{if(!content.IsDisposed){content.Parent=null;DockContent(content,floatingOrigins.GetValueOrDefault(content,origin));}};
        return form;
    }
    public bool IsFloating(Control content)=>floatingOrigins.ContainsKey(content);
}
