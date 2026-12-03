using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTTokenEdit:UserControl
{
    private readonly RTFlowLayoutPanel tokens=new(){Dock=DockStyle.Fill,AutoScroll=true};
    private readonly RTRoundedTextEdit entry=new(){Dock=DockStyle.Bottom,PlaceholderText="Type and press Enter"};
    private readonly List<string> values=new();
    public RTTokenEdit(){Height=110;Controls.Add(tokens);Controls.Add(entry);entry.KeyDown+=(_,e)=>{if(e.KeyCode!=Keys.Enter)return;e.SuppressKeyPress=true;AddToken(entry.Text);entry.Text="";};}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public IReadOnlyList<string> Tokens=>values.ToArray();
    public event EventHandler? TokensChanged;
    public void AddToken(string text){text=text.Trim();if(text.Length==0||values.Contains(text,StringComparer.OrdinalIgnoreCase))return;values.Add(text);Rebuild();TokensChanged?.Invoke(this,EventArgs.Empty);}
    public void RemoveToken(string text){if(!values.Remove(text))return;Rebuild();TokensChanged?.Invoke(this,EventArgs.Empty);}
    private void Rebuild(){while(tokens.Controls.Count>0)tokens.Controls[0].Dispose();foreach(var value in values){var b=new RTButton{Text=value+" ×",AutoSize=true,VisualStyle=RTButtonStyle.Outline,Shape=RTButtonShape.Pill};b.Click+=(_,_)=>RemoveToken(value);tokens.Controls.Add(b);}}
}