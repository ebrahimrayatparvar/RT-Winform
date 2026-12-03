using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTFindReplacePanel:UserControl
{
    private readonly RTRoundedTextEdit find=new(){Width=160,PlaceholderText="Find"};
    private readonly RTRoundedTextEdit replace=new(){Width=160,PlaceholderText="Replace"};
    private readonly RTButton next=new(){Text="Next",Width=72,VisualStyle=RTButtonStyle.Outline};
    private readonly RTButton replaceOne=new(){Text="Replace",Width=82};
    private readonly RTButton replaceAll=new(){Text="All",Width=60};
    private TextBoxBase? editor;
    [DefaultValue(StringComparison.CurrentCultureIgnoreCase)]public StringComparison Comparison{get;set;}=StringComparison.CurrentCultureIgnoreCase;
    public RTFindReplacePanel(){Height=42;var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false};flow.Controls.AddRange(new Control[]{find,replace,next,replaceOne,replaceAll});Controls.Add(flow);next.Click+=(_,_)=>FindNext();replaceOne.Click+=(_,_)=>ReplaceCurrent();replaceAll.Click+=(_,_)=>ReplaceAll();}
    public void Attach(TextBoxBase value)=>editor=value??throw new ArgumentNullException(nameof(value));
    public bool FindNext()
    {
        if(editor is null||find.Text.Length==0)return false;int start=Math.Min(editor.TextLength,editor.SelectionStart+Math.Max(1,editor.SelectionLength));int i=editor.Text.IndexOf(find.Text,start,Comparison);if(i<0)i=editor.Text.IndexOf(find.Text,0,Comparison);if(i<0)return false;editor.SelectionStart=i;editor.SelectionLength=find.Text.Length;editor.ScrollToCaret();editor.Focus();return true;
    }
    public bool ReplaceCurrent(){if(editor is null||editor.ReadOnly)return false;if(editor.SelectionLength==find.Text.Length&&string.Equals(editor.SelectedText,find.Text,Comparison)){editor.SelectedText=replace.Text;FindNext();return true;}return FindNext();}
    public int ReplaceAll()
    {
        if(editor is null||editor.ReadOnly||find.Text.Length==0)return 0;int count=0,pos=0;string input=editor.Text;var sb=new System.Text.StringBuilder();
        while(true){int i=input.IndexOf(find.Text,pos,Comparison);if(i<0){sb.Append(input,pos,input.Length-pos);break;}sb.Append(input,pos,i-pos);sb.Append(replace.Text);count++;pos=i+find.Text.Length;}
        if(count>0)editor.Text=sb.ToString();return count;
    }
}
