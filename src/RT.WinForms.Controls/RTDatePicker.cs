using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public class RTDatePicker : UserControl
{
    private readonly RTDateEdit editor=new(){Dock=DockStyle.Fill};
    private readonly RTButton open=new(){Text="▦",Dock=DockStyle.Right,Width=36,VisualStyle=RTButtonStyle.Outline};
    public RTDatePicker(){Height=32;Controls.Add(editor);Controls.Add(open);open.Click+=(_,_)=>ShowCalendar();editor.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Value {get=>editor.Value;set=>editor.Value=value;}
    public event EventHandler? ValueChanged;
    private void ShowCalendar()
    {
        using var form=new Form{Text="Select date",StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MinimizeBox=false,MaximizeBox=false,ClientSize=new Size(360,360),ShowInTaskbar=false};
        var calendar=new RTCalendarControl{Dock=DockStyle.Fill,Value=Value??DateTime.Today};
        var ok=new RTButton{Text="Select",Dock=DockStyle.Bottom,DialogResult=DialogResult.OK};
        var cancel=new RTButton{Text="Cancel",Dock=DockStyle.Bottom,DialogResult=DialogResult.Cancel,VisualStyle=RTButtonStyle.Outline};
        form.Controls.Add(calendar);form.Controls.Add(cancel);form.Controls.Add(ok);form.AcceptButton=ok;form.CancelButton=cancel;
        if(form.ShowDialog(FindForm())==DialogResult.OK)Value=calendar.Value;
    }
}