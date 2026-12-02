using RT.WinForms.Core;
using RT.WinForms.Controls;
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var form=new Form { Text="RT WinForms — Component Gallery", Width=850, Height=480, AutoScaleMode=AutoScaleMode.Dpi };
        var panel=new FlowLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(20), AutoScroll=true }; form.Controls.Add(panel);
        var skins=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=180 }; skins.DataSource=Enum.GetValues<RTSkin>(); skins.SelectedIndexChanged += (_,_)=> { RTThemeManager.Apply((RTSkin)skins.SelectedItem!); form.BackColor=RTThemeManager.Current.Surface; panel.BackColor=form.BackColor; }; panel.Controls.Add(skins);
        var calendars=new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=150 }; calendars.DataSource=Enum.GetValues<RTCalendarKind>(); calendars.SelectedIndexChanged+=(_,_)=>RTCalendar.Apply((RTCalendarKind)calendars.SelectedItem!); panel.Controls.Add(calendars);
        panel.Controls.Add(new RTDateEdit { Value=DateTime.Today, Width=150 });
        foreach(var shape in Enum.GetValues<RTButtonShape>()) foreach(var style in Enum.GetValues<RTButtonStyle>()) panel.Controls.Add(new RTButton { Shape=shape, VisualStyle=style, Text=shape==RTButtonShape.Circle?"✓":$"{shape} / {style}", Size=shape==RTButtonShape.Circle?new Size(48,48):new Size(165,42) });
        Application.Run(form);
    }
}