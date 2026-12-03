namespace RT.WinForms.Core;
public static class RTAccessibility
{
    public static T Configure<T>(T control,string name,string? description=null,AccessibleRole role=AccessibleRole.Default) where T:Control
    {
        ArgumentNullException.ThrowIfNull(control);if(string.IsNullOrWhiteSpace(name))throw new ArgumentException("Accessible name is required.",nameof(name));
        control.AccessibleName=name;control.AccessibleDescription=description;if(role!=AccessibleRole.Default)control.AccessibleRole=role;return control;
    }
    public static void ApplyDirection(Control root,bool rightToLeft)
    {
        ArgumentNullException.ThrowIfNull(root);root.RightToLeft=rightToLeft?RightToLeft.Yes:RightToLeft.No;
        if(root is Form form)form.RightToLeftLayout=rightToLeft;
        foreach(Control child in root.Controls)ApplyDirection(child,rightToLeft);
    }
    public static IEnumerable<Control> FindMissingNames(Control root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if(root.TabStop&&string.IsNullOrWhiteSpace(root.AccessibleName)&&string.IsNullOrWhiteSpace(root.Text))yield return root;
        foreach(Control child in root.Controls)foreach(var missing in FindMissingNames(child))yield return missing;
    }
}
