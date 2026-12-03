using System.ComponentModel;

namespace RT.WinForms.Controls;

[DefaultEvent(nameof(ButtonClick))]
public class RTButtonEdit:UserControl
{
    protected readonly RTRoundedTextEdit Editor=new(){Dock=DockStyle.Fill};
    protected readonly RTButton ActionButton=new(){Dock=DockStyle.Right,Width=40,Text="…",VisualStyle=RTButtonStyle.Outline};

    public RTButtonEdit()
    {
        Height=36;Controls.Add(Editor);Controls.Add(ActionButton);
        ActionButton.Click+=(_,e)=>ButtonClick?.Invoke(this,e);
        Editor.TextChanged+=(_,e)=>OnTextChanged(e);
    }

    [Browsable(true),DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override string Text{get=>Editor?.Text??base.Text;set{if(Editor is null)base.Text=value;else Editor.Text=value;}}
    [DefaultValue("…")]public string ButtonText{get=>ActionButton.Text;set=>ActionButton.Text=value;}
    [DefaultValue("")]public string PlaceholderText{get=>Editor.PlaceholderText;set=>Editor.PlaceholderText=value;}
    [DefaultValue(false)]public bool ReadOnly{get=>Editor.ReadOnly;set=>Editor.ReadOnly=value;}
    public event EventHandler? ButtonClick;
}

public class RTMemoPopupEdit:RTButtonEdit
{
    [DefaultValue(320)]public int PopupWidth{get;set;}=320;
    [DefaultValue(220)]public int PopupHeight{get;set;}=220;

    public RTMemoPopupEdit(){ButtonText="▤";ButtonClick+=(_,_)=>OpenMemo();}

    private void OpenMemo()
    {
        using var form=new Form{Text="Edit text",StartPosition=FormStartPosition.CenterParent,Width=Math.Max(220,PopupWidth),Height=Math.Max(160,PopupHeight),MinimizeBox=false,MaximizeBox=false};
        var memo=new RTMemoEdit{Dock=DockStyle.Fill,Text=Text,ScrollBars=ScrollBars.Vertical};
        var bar=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text="OK",DialogResult=DialogResult.OK};var cancel=new RTButton{Text="Cancel",VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        bar.Controls.Add(ok);bar.Controls.Add(cancel);form.Controls.Add(memo);form.Controls.Add(bar);form.AcceptButton=ok;form.CancelButton=cancel;
        if(form.ShowDialog(this)==DialogResult.OK)Text=memo.Text;
    }
}

public class RTFilePathEdit:RTButtonEdit
{
    [DefaultValue("All files|*.*")]public string Filter{get;set;}="All files|*.*";
    [DefaultValue(false)]public bool CheckFileExists{get;set;}
    public RTFilePathEdit(){PlaceholderText="Select file...";ButtonClick+=(_,_)=>Browse();}
    private void Browse()
    {
        using var dialog=new OpenFileDialog{Filter=Filter,CheckFileExists=CheckFileExists};
        if(!string.IsNullOrWhiteSpace(Text)){try{dialog.FileName=Path.GetFileName(Text);var dir=Path.GetDirectoryName(Text);if(!string.IsNullOrWhiteSpace(dir)&&Directory.Exists(dir))dialog.InitialDirectory=dir;}catch(ArgumentException){}}
        if(dialog.ShowDialog(this)==DialogResult.OK)Text=dialog.FileName;
    }
}

public class RTFolderPathEdit:RTButtonEdit
{
    public RTFolderPathEdit(){PlaceholderText="Select folder...";ButtonClick+=(_,_)=>Browse();}
    private void Browse()
    {
        using var dialog=new FolderBrowserDialog{SelectedPath=Directory.Exists(Text)?Text:string.Empty,UseDescriptionForTitle=true,Description="Select folder"};
        if(dialog.ShowDialog(this)==DialogResult.OK)Text=dialog.SelectedPath;
    }
}
