using RT.WinForms.Core;
using RT.WinForms.Controls;
internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var form = new Form { Text="RT WinForms — Component Gallery", Width=1000, Height=640, AutoScaleMode=AutoScaleMode.Dpi };
        var panel = new FlowLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(20), AutoScroll=true };
        form.Controls.Add(panel);
        var skins = new RTComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=180, DataSource=Enum.GetValues<RTSkin>() };
        skins.SelectedIndexChanged += (_,_)=> { if(skins.SelectedItem is RTSkin skin) RTThemeManager.Apply(skin); };
        void ApplySurface() { form.BackColor=RTThemeManager.Current.Surface; panel.BackColor=form.BackColor; }
        EventHandler changed = (_,_)=>ApplySurface();
        RTThemeManager.Changed += changed;
        ApplySurface();
        panel.Controls.Add(skins);
        var calendars = new RTComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=150, DataSource=Enum.GetValues<RTCalendarKind>() };
        calendars.SelectedIndexChanged += (_,_)=> { if(calendars.SelectedItem is RTCalendarKind kind) RTCalendar.Apply(kind); };
        panel.Controls.Add(calendars);
        panel.Controls.Add(new RTDateEdit { Value=DateTime.Today, Width=150 });
        panel.Controls.Add(new RTTextBox { PlaceholderText="Search...", Width=220 });
        panel.Controls.Add(new RTSpinEdit { Minimum=0, Maximum=1000000, DecimalPlaces=2, Increment=0.25m, Width=150 });
        panel.Controls.Add(new RTToggleSwitch { Text="Enabled", Checked=true });
        var container=new RTPanel { Width=230, Height=75, Padding=new Padding(10), BorderStyle=BorderStyle.FixedSingle };
        container.Controls.Add(new RTTextBox { Dock=DockStyle.Top, PlaceholderText="Inside RTPanel" });
        panel.Controls.Add(container);
        foreach(var shape in Enum.GetValues<RTButtonShape>())
            foreach(var style in Enum.GetValues<RTButtonStyle>())
                panel.Controls.Add(new RTButton { Shape=shape, VisualStyle=style, Text=shape==RTButtonShape.Circle?"✓":$"{shape} / {style}", Size=shape==RTButtonShape.Circle?new Size(48,48):new Size(165,42) });
        try { Application.Run(form); } finally { RTThemeManager.Changed -= changed; }
    }
}