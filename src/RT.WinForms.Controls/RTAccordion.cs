using RT.WinForms.Core;
using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTAccordion:RTFlowLayoutPanel
{
    private readonly List<(RTButton Header,RTPanel Content)> sections=new();
    [DefaultValue(true)]public bool SingleExpanded {get;set;}=true;
    public RTAccordion(){FlowDirection=FlowDirection.TopDown;WrapContents=false;AutoScroll=true;}
    public RTPanel AddSection(string title,int expandedHeight=150)
    {
        if(expandedHeight<1)throw new ArgumentOutOfRangeException(nameof(expandedHeight));
        var header=new RTButton{Text=title,VisualStyle=RTButtonStyle.Outline,Height=38,TextAlign=ContentAlignment.MiddleLeft};
        var content=new RTPanel{Height=expandedHeight,Visible=false};
        sections.Add((header,content));Controls.Add(header);Controls.Add(content);
        header.Click+=(_,_)=>{bool open=!content.Visible;if(SingleExpanded)foreach(var s in sections)s.Content.Visible=false;content.Visible=open;};
        ResizeSections();return content;
    }
    protected override void OnSizeChanged(EventArgs e){base.OnSizeChanged(e);if(sections is not null)ResizeSections();}
    private void ResizeSections(){foreach(var s in sections)s.Header.Width=s.Content.Width=Math.Max(1,ClientSize.Width-SystemInformation.VerticalScrollBarWidth-12);}
}