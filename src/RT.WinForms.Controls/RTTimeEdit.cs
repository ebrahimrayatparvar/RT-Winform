using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTTimeEdit:UserControl
{
    private readonly RTRoundedTextEdit editor=new(){Dock=DockStyle.Fill};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=38,Text="◷",VisualStyle=RTButtonStyle.Outline};
    private TimeOnly value;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TimeOnly Value{get=>value;set{if(this.value==value)return;this.value=value;editor.Text=value.ToString("HH:mm:ss",CultureInfo.InvariantCulture);ValueChanged?.Invoke(this,EventArgs.Empty);}}
    public event EventHandler? ValueChanged;
    public RTTimeEdit(){Height=36;Controls.Add(editor);Controls.Add(button);editor.Text="00:00:00";editor.Validating+=ValidateText;button.Click+=(_,_)=>OpenPicker();}
    private void ValidateText(object? sender,CancelEventArgs e){if(TimeOnly.TryParseExact(editor.Text,new[]{"HH:mm","HH:mm:ss"},CultureInfo.InvariantCulture,DateTimeStyles.None,out var time)){Value=time;editor.Invalid=false;}else{editor.Invalid=true;e.Cancel=true;}}
    private void OpenPicker()
    {
        using var form=new Form{Text="Select time",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(300,120),MaximizeBox=false,MinimizeBox=false};
        var picker=new RTTimePicker{Value=Value,Dock=DockStyle.Top};var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=46,FlowDirection=FlowDirection.RightToLeft};
        var ok=new RTButton{Text=RTLocalization.Text("Common.OK","OK"),DialogResult=DialogResult.OK};var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};
        buttons.Controls.Add(ok);buttons.Controls.Add(cancel);form.Controls.Add(picker);form.Controls.Add(buttons);form.AcceptButton=ok;form.CancelButton=cancel;
        if(form.ShowDialog(this)==DialogResult.OK)Value=picker.Value;
    }
}
