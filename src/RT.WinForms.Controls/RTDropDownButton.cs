using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTDropDownButton : RTButton
{
    [DefaultValue(null)]public ContextMenuStrip? DropDownMenu{get;set;}
    protected override void OnClick(EventArgs e){base.OnClick(e);DropDownMenu?.Show(this,new Point(0,Height));}
}
public class RTSplitButton : UserControl
{
    private readonly RTButton main=new(){Dock=DockStyle.Fill};
    private readonly RTDropDownButton arrow=new(){Dock=DockStyle.Right,Width=32,Text="▼"};
    public RTSplitButton(){Height=40;Controls.Add(main);Controls.Add(arrow);main.Click+=(_,e)=>OnClick(e);}
    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override string Text{get=>main?.Text??base.Text;set{base.Text=value;if(main is not null)main.Text=value;}}
    [DefaultValue(null)]public ContextMenuStrip? DropDownMenu{get=>arrow.DropDownMenu;set=>arrow.DropDownMenu=value;}
}