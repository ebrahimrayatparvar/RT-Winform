using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTPasswordEdit:UserControl
{
    private readonly RTTextBox editor=new(){Dock=DockStyle.Fill,UseSystemPasswordChar=true};
    private readonly RTButton toggle=new(){Dock=DockStyle.Right,Width=64,Text="Show",VisualStyle=RTButtonStyle.Outline};
    public RTPasswordEdit(){Height=32;Controls.Add(editor);Controls.Add(toggle);toggle.Click+=(_,_)=>{editor.UseSystemPasswordChar=!editor.UseSystemPasswordChar;toggle.Text=editor.UseSystemPasswordChar?"Show":"Hide";};editor.TextChanged+=(_,e)=>OnTextChanged(e);editor.Leave+=(_,_)=>{editor.UseSystemPasswordChar=true;toggle.Text="Show";};}
    public void SelectAll()=>editor.SelectAll();
    public void Clear()=>editor.Clear();

    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Text{get=>editor?.Text??base.Text;set{if(editor is null)base.Text=value;else editor.Text=value;}}
}