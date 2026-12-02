namespace RT.WinForms.Controls;
public static class RTColorDialog
{
    public static bool TrySelect(IWin32Window? owner, Color initial, out Color color)
    { using var dialog = new ColorDialog { Color=initial, FullOpen=true }; bool accepted=dialog.ShowDialog(owner)==DialogResult.OK; color=accepted?dialog.Color:initial; return accepted; }
}
public static class RTFontDialog
{
    // The returned font is an independent owned copy; the caller must dispose it.
    public static Font? Select(IWin32Window? owner, Font initial)
    { using var dialog=new FontDialog { Font=initial, ShowEffects=true }; return dialog.ShowDialog(owner)==DialogResult.OK ? (Font)dialog.Font.Clone() : null; }
}
public static class RTMessageBox
{
    public static DialogResult Show(IWin32Window? owner,string text,string caption,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None)
        => MessageBox.Show(owner,text,caption,buttons,icon);
}