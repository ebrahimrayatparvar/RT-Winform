using RT.WinForms.Core;
namespace RT.WinForms.Controls;
/// <summary>Theme-aware owner-drawn combo items retaining native data binding, editing and accessibility.</summary>
public class RTComboBox:ComboBox
{
    [System.ComponentModel.DefaultValue(false)] public bool Searchable { get; set; }
    [System.ComponentModel.DefaultValue(true)] public bool ClearOnEscape { get; set; } = true;

    public RTComboBox()
    {
        FlatStyle=FlatStyle.Flat;DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=Math.Max(22,Font.Height+8);
        ApplyTheme();RTThemeManager.Changed+=OnThemeChanged;
    }
    private void OnThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Invalidate();}
    protected override void OnDropDown(EventArgs e){if(Searchable&&DropDownStyle!=ComboBoxStyle.DropDownList){AutoCompleteMode=AutoCompleteMode.SuggestAppend;AutoCompleteSource=AutoCompleteSource.ListItems;}base.OnDropDown(e);}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData){if(ClearOnEscape&&keyData==Keys.Escape){SelectedIndex=-1;if(DropDownStyle!=ComboBoxStyle.DropDownList)Text=string.Empty;DroppedDown=false;return true;}return base.ProcessCmdKey(ref msg,keyData);}
    protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ItemHeight=Math.Max(22,Font.Height+8);}
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if(e.Index<0){e.DrawBackground();return;}var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;bool selected=(e.State&DrawItemState.Selected)!=0;
        using var bg=new SolidBrush(selected?p.Hover:t.Surface);e.Graphics.FillRectangle(bg,e.Bounds);
        string text=GetItemText(Items[e.Index]);var rect=Rectangle.Inflate(e.Bounds,-8,0);var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
        TextRenderer.DrawText(e.Graphics,text,Font,rect,Enabled?t.Text:p.Disabled,flags);
        if((e.State&DrawItemState.Focus)!=0)e.DrawFocusRectangle();
    }
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=OnThemeChanged;base.Dispose(disposing);}
}