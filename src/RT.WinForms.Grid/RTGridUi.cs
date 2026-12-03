using RT.WinForms.Core;
namespace RT.WinForms.Grid;
internal static class RTGridUi
{
    public static void ApplyDialog(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);
        form.RightToLeft=RTSettings.Current.RightToLeft?RightToLeft.Yes:RightToLeft.No;
        form.RightToLeftLayout=RTSettings.Current.RightToLeft;
        var t=RTThemeManager.Current;form.BackColor=t.Surface;form.ForeColor=t.Text;
        Apply(form,t);
    }
    private static void Apply(Control root,RTTheme t)
    {
        foreach(Control c in root.Controls)
        {
            c.ForeColor=t.Text;
            switch(c)
            {
                case Button b:
                    b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=t.Border;b.BackColor=t.Surface;break;
                case TextBoxBase tb:tb.BackColor=t.Surface;break;
                case ComboBox cb:cb.BackColor=t.Surface;break;
                case CheckedListBox clb:clb.BackColor=t.Surface;break;
                case ListBox lb:lb.BackColor=t.Surface;break;
                default:if(c.BackColor!=Color.Transparent)c.BackColor=t.Surface;break;
            }
            Apply(c,t);
        }
    }
}