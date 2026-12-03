namespace RT.WinForms.Controls;
public class RTHyperLinkEdit:LinkLabel
{
    public RTHyperLinkEdit(){AutoSize=true;LinkClicked+=(_,_)=>LinkActivated?.Invoke(this,EventArgs.Empty);}
    public event EventHandler? LinkActivated;
    // Navigation is explicitly owned by the application; no automatic shell execution.
}