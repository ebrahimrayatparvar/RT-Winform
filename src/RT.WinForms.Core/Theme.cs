using System.Drawing;
namespace RT.WinForms.Core;
public enum RTSkin { ModernLight, ModernDark, Flat, Classic, Fluent, HighContrast }
public sealed record RTTheme(Color Surface, Color Text, Color Accent, Color AccentText, Color Border, int Radius)
{
    public static RTTheme FromSkin(RTSkin skin) => skin switch
    {
        RTSkin.ModernDark => new(Color.FromArgb(30,33,45), Color.WhiteSmoke, Color.FromArgb(113,83,220), Color.White, Color.FromArgb(80,84,100), 8),
        RTSkin.Classic => new(SystemColors.Control, SystemColors.ControlText, SystemColors.Highlight, SystemColors.HighlightText, SystemColors.ControlDark, 0),
        RTSkin.HighContrast => new(SystemColors.Window, SystemColors.WindowText, SystemColors.Highlight, SystemColors.HighlightText, SystemColors.WindowText, 0),
        _ => new(Color.White, Color.FromArgb(30,41,59), Color.FromArgb(79,70,229), Color.White, Color.FromArgb(203,213,225), skin == RTSkin.Flat ? 0 : 8)
    };
}
// Call from the UI thread. Controls unsubscribe when disposed.
public static class RTThemeManager
{
    public static RTTheme Current { get; private set; } = RTTheme.FromSkin(RTSkin.ModernLight);
    public static event EventHandler? Changed;
    public static void Apply(RTTheme theme) { ArgumentNullException.ThrowIfNull(theme); Current = theme; Changed?.Invoke(null, EventArgs.Empty); }
    public static void Apply(RTSkin skin) => Apply(RTTheme.FromSkin(skin));
}