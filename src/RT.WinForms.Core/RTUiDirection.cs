namespace RT.WinForms.Core;

public static class RTUiDirection
{
    /// <summary>Applies RTL/LTR direction recursively without changing persisted data or calendar values.</summary>
    public static void Apply(Control root,bool rightToLeft)
    {
        ArgumentNullException.ThrowIfNull(root);
        var value=rightToLeft?RightToLeft.Yes:RightToLeft.No;
        var stack=new Stack<Control>();stack.Push(root);
        while(stack.TryPop(out var control))
        {
            control.RightToLeft=value;
            if(control is Form form)form.RightToLeftLayout=rightToLeft;
            foreach(Control child in control.Controls)stack.Push(child);
        }
    }

    public static bool IsRightToLeft(Control control)=>control.RightToLeft==RightToLeft.Yes;
}
