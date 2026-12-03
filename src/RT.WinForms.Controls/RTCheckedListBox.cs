using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;

public class RTCheckedListBox:CheckedListBox
{
    [DefaultValue(true)]public bool AlternateRows{get;set;}=true;
    public RTCheckedListBox()
    {
        CheckOnClick=true;BorderStyle=BorderStyle.None;IntegralHeight=false;DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=24;
        DrawItem+=DrawRtItem;RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }
    public IReadOnlyList<T> CheckedValues<T>()=>CheckedItems.Cast<object>().OfType<T>().ToArray();
    public void CheckAll(bool value=true){BeginUpdate();try{for(int i=0;i<Items.Count;i++)SetItemChecked(i,value);}finally{EndUpdate();}}
    public void SetChecked(Func<object,bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);BeginUpdate();try{for(int i=0;i<Items.Count;i++)SetItemChecked(i,predicate(Items[i]));}finally{EndUpdate();}
    }
    private void DrawRtItem(object? sender,DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=Items.Count)return;var t=RTThemeManager.Current;var p=RTThemeManager.Profile.Palette;bool selected=(e.State&DrawItemState.Selected)!=0,checkedItem=GetItemChecked(e.Index);
        Color bg=selected?t.Accent:AlternateRows&&e.Index%2==1?p.SurfaceAlt:t.Surface,fg=selected?t.AccentText:t.Text;using var b=new SolidBrush(bg);e.Graphics.FillRectangle(b,e.Bounds);
        var box=new Rectangle(e.Bounds.X+6,e.Bounds.Y+(e.Bounds.Height-14)/2,14,14);ControlPaint.DrawCheckBox(e.Graphics,box,checkedItem?ButtonState.Checked:ButtonState.Normal);
        var text=new Rectangle(box.Right+7,e.Bounds.Y,e.Bounds.Width-box.Right-11,e.Bounds.Height);TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,text,fg,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(RightToLeft==RightToLeft.Yes?TextFormatFlags.Right:TextFormatFlags.Left));
        if((e.State&DrawItemState.Focus)!=0)ControlPaint.DrawFocusRectangle(e.Graphics,e.Bounds);
    }
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=t.Surface;ForeColor=t.Text;Invalidate();}
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}