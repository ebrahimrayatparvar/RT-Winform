using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

/// <summary>A checkbox-based switch retaining keyboard, binding and checked events.</summary>
public class RTToggleSwitch : CheckBox
{
    public RTToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AutoSize = false;
        Size = new Size(160, 32);
        RTThemeManager.Changed += OnThemeChanged;
    }
    private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();
    protected override void OnCheckedChanged(EventArgs e) { base.OnCheckedChanged(e); Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var theme = RTThemeManager.Current;
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? theme.Surface);
        if (Width < 4 || Height < 4) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int h = Math.Min(Height - 4, Math.Max(4, LogicalToDeviceUnits(20)));
        int w = Math.Min(Width - 2, h * 2);
        if (w < h) return;
        bool rtl = RightToLeft == RightToLeft.Yes;
        int x = rtl ? Width - w - 1 : 1;
        int y = (Height - h) / 2;
        using var track = new GraphicsPath();
        track.AddArc(x, y, h, h, 90, 180);
        track.AddArc(x + w - h, y, h, h, 270, 180);
        track.CloseFigure();
        using var fill = new SolidBrush(!Enabled ? SystemColors.ControlDark : Checked ? theme.Accent : theme.Border);
        g.FillPath(fill, track);
        int inset = Math.Max(1, LogicalToDeviceUnits(2));
        int d = h - inset * 2;
        if (d > 0)
        {
            using var thumb = new SolidBrush(Checked ? theme.AccentText : theme.Surface);
            g.FillEllipse(thumb, (Checked ^ rtl) ? x+w-h+inset : x+inset, y+inset, d,d);
        }
        int gap = LogicalToDeviceUnits(8);
        var label = rtl ? new Rectangle(0,0,x-gap,Height) : new Rectangle(x+w+gap,0,Width-x-w-gap,Height);
        if (label.Width > 0)
            TextRenderer.DrawText(g, Text, Font, label, Enabled ? theme.Text : SystemColors.GrayText,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                (rtl ? TextFormatFlags.Right | TextFormatFlags.RightToLeft : TextFormatFlags.Left));
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) RTThemeManager.Changed -= OnThemeChanged;
        base.Dispose(disposing);
    }
}