using System.ComponentModel;
using System.Drawing.Drawing2D;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
[DefaultEvent(nameof(ValueChanged))]
public class RTNumericEdit:UserControl
{
    private readonly NumericUpDown editor=new(){BorderStyle=BorderStyle.None,ThousandsSeparator=true};
    private int radius=8;
    public RTNumericEdit(){Height=36;Controls.Add(editor);editor.ValueChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);editor.Enter+=(_,_)=>Invalidate();editor.Leave+=(_,_)=>Invalidate();RTThemeManager.Changed+=Changed;ApplyTheme();}
    [DefaultValue(typeof(decimal),"0")]public decimal Value{get=>editor.Value;set=>editor.Value=Math.Clamp(value,editor.Minimum,editor.Maximum);}
    [DefaultValue(typeof(decimal),"0")]public decimal Minimum{get=>editor.Minimum;set=>editor.Minimum=value;}
    [DefaultValue(typeof(decimal),"100")]public decimal Maximum{get=>editor.Maximum;set=>editor.Maximum=value;}
    [DefaultValue(typeof(decimal),"1")]public decimal Increment{get=>editor.Increment;set=>editor.Increment=value;}
    [DefaultValue(0)]public int DecimalPlaces{get=>editor.DecimalPlaces;set=>editor.DecimalPlaces=value;}
    [DefaultValue(8)]public int CornerRadius{get=>radius;set{radius=Math.Max(0,value);Invalidate();}}
    public event EventHandler? ValueChanged;
    private void Changed(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=editor.BackColor=t.Surface;ForeColor=editor.ForeColor=t.Text;Invalidate();}
    protected override void OnLayout(LayoutEventArgs e){base.OnLayout(e);int pad=Math.Max(6,LogicalToDeviceUnits(10));editor.Bounds=new Rectangle(pad,Math.Max(0,(Height-editor.PreferredHeight)/2),Math.Max(20,Width-pad*2),editor.PreferredHeight);}
    protected override void OnPaintBackground(PaintEventArgs e){var t=RTThemeManager.Current;e.Graphics.Clear(Parent?.BackColor??t.Surface);var rect=Rectangle.Inflate(ClientRectangle,-1,-1);if(rect.Width<1||rect.Height<1)return;e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var path=RTRenderer.Rounded(rect,LogicalToDeviceUnits(radius));using var brush=new SolidBrush(t.Surface);e.Graphics.FillPath(brush,path);using var pen=new Pen(ContainsFocus?t.Accent:t.Border);e.Graphics.DrawPath(pen,path);}
    protected override void OnEnter(EventArgs e){base.OnEnter(e);editor.Focus();}
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=Changed;base.Dispose(disposing);}
}