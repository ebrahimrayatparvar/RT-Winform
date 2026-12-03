using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

/// <summary>A themed decimal numeric editor using native range, parsing and spin semantics.</summary>
public class RTSpinEdit : NumericUpDown
{
    [DefaultValue(true)]public bool SelectAllOnFocus{get;set;}=true;
    [DefaultValue(true)]public bool MouseWheelChangesValue{get;set;}=true;
    [DefaultValue(1)]public int MouseWheelSteps{get;set;}=1;
    [DefaultValue(false)]public bool AccelerateWithControl{get;set;}

    public RTSpinEdit()
    {
        BorderStyle=BorderStyle.FixedSingle;TextAlign=HorizontalAlignment.Right;
        ApplyTheme();RTThemeManager.Changed+=OnThemeChanged;
    }

    private void OnThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var theme=RTThemeManager.Current;BackColor=theme.Surface;ForeColor=theme.Text;Invalidate(true);}

    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        if(SelectAllOnFocus)Select(0,Text.Length);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if(!MouseWheelChangesValue){base.OnMouseWheel(e);return;}
        int direction=Math.Sign(e.Delta);if(direction==0)return;
        int steps=Math.Max(1,MouseWheelSteps);
        if(AccelerateWithControl&&(ModifierKeys&Keys.Control)==Keys.Control)steps*=10;
        decimal next=Value+Increment*direction*steps;Value=Math.Clamp(next,Minimum,Maximum);
        if(e is HandledMouseEventArgs handled)handled.Handled=true;
    }

    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(keyData==Keys.Escape){Select(0,0);return true;}
        if(keyData==(Keys.Control|Keys.A)){Select(0,Text.Length);return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=OnThemeChanged;base.Dispose(disposing);}
}