using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTButtonGroup:RTFlowLayoutPanel
{
    private int selected=-1;
    private readonly List<RTButton> buttons=new();
    public RTButtonGroup(){WrapContents=false;Height=46;}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex{get=>selected;set{if(value< -1||value>=buttons.Count)throw new ArgumentOutOfRangeException(nameof(value));if(selected==value)return;selected=value;for(int i=0;i<buttons.Count;i++)buttons[i].VisualStyle=i==value?RTButtonStyle.Primary:RTButtonStyle.Outline;SelectedIndexChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? SelectedIndexChanged;
    public void SetItems(IEnumerable<string> items){foreach(var b in buttons)b.Dispose();buttons.Clear();selected=-1;foreach(var caption in items){int index=buttons.Count;var b=new RTButton{Text=caption,VisualStyle=RTButtonStyle.Outline,Width=100};b.Click+=(_,_)=>SelectedIndex=index;buttons.Add(b);Controls.Add(b);}}
}