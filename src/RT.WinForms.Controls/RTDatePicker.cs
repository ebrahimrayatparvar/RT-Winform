using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTDatePicker:UserControl
{
    private readonly RTDateEdit editor=new(){Dock=DockStyle.Fill};
    private readonly RTButton open=new(){Text="▦",Dock=DockStyle.Right,Width=36,VisualStyle=RTButtonStyle.Outline};
    private ToolStripDropDown? popup;
    [DefaultValue(false)]public bool CloseOnSelection{get;set;}=true;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Value{get=>editor.Value;set=>editor.Value=value;}
    public event EventHandler? ValueChanged;
    public RTDatePicker(){Height=36;Controls.Add(editor);Controls.Add(open);open.Click+=(_,_)=>ShowCalendar();editor.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);}
    public void ShowCalendar()
    {
        ClosePopup();
        var calendar=new RTCalendarControl{Value=Value??DateTime.Today,Margin=Padding.Empty};
        calendar.ValueChanged+=(_,_)=>{var old=Value;var selected=calendar.Value;if(old.HasValue)selected=selected.Date+old.Value.TimeOfDay;Value=selected;if(CloseOnSelection)ClosePopup();};
        var host=new ToolStripControlHost(calendar){AutoSize=false,Size=calendar.Size,Margin=Padding.Empty,Padding=Padding.Empty};
        popup=new ToolStripDropDown{Padding=Padding.Empty,AutoClose=true};popup.Items.Add(host);popup.Closed+=(_,_)=>{if(popup is not null){var p=popup;popup=null;p.Dispose();}};
        var screen=PointToScreen(new Point(0,Height));var area=Screen.FromControl(this).WorkingArea;
        int x=Math.Clamp(screen.X,area.Left,Math.Max(area.Left,area.Right-calendar.Width));
        int y=screen.Y+calendar.Height<=area.Bottom?screen.Y:Math.Max(area.Top,PointToScreen(Point.Empty).Y-calendar.Height);
        popup.Show(new Point(x,y));
    }
    public void ClosePopup(){if(popup is null)return;var p=popup;popup=null;p.Close();p.Dispose();}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(keyData==(Keys.Alt|Keys.Down)||keyData==Keys.F4){ShowCalendar();return true;}if(keyData==Keys.Escape&&popup is not null){ClosePopup();return true;}return base.ProcessCmdKey(ref msg,keyData);}
    protected override void Dispose(bool disposing){if(disposing)ClosePopup();base.Dispose(disposing);}
}