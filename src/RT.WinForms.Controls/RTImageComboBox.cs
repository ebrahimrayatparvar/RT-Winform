using System.ComponentModel;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public sealed record RTImageComboItem(object Key,string Caption,Image? Image=null,Color? Accent=null);

[DefaultEvent(nameof(ValueChanged))]
public class RTImageComboBox:ComboBox
{
    private RTImageComboItem[] items=Array.Empty<RTImageComboItem>();
    private int imageSize=20;

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value
    {
        get=>SelectedItem is RTImageComboItem item?item.Key:null;
        set
        {
            int index=Array.FindIndex(items,x=>Equals(x.Key,value));SelectedIndex=index;
        }
    }

    [DefaultValue(20)]public int ImageSize{get=>imageSize;set{imageSize=Math.Clamp(value,12,64);UpdateMetrics();Invalidate();}}
    public event EventHandler? ValueChanged;

    public RTImageComboBox()
    {
        DrawMode=DrawMode.OwnerDrawFixed;DropDownStyle=ComboBoxStyle.DropDownList;IntegralHeight=false;
        SelectedIndexChanged+=(_,_)=>ValueChanged?.Invoke(this,EventArgs.Empty);
        RTThemeManager.Changed+=ThemeChanged;ApplyTheme();UpdateMetrics();
    }

    public void SetItems(IEnumerable<RTImageComboItem> value)
    {
        ArgumentNullException.ThrowIfNull(value);var next=value.ToArray();
        if(next.Any(x=>x.Key is null||string.IsNullOrWhiteSpace(x.Caption))||next.Select(x=>x.Key).Distinct().Count()!=next.Length)
            throw new ArgumentException("Image combo items require unique non-null keys and captions.",nameof(value));
        object? selected=Value;items=next;
        BeginUpdate();try{Items.Clear();Items.AddRange(next.Cast<object>().ToArray());}finally{EndUpdate();}
        Value=selected;if(SelectedIndex<0&&Items.Count>0)SelectedIndex=0;
    }

    private void UpdateMetrics(){ItemHeight=Math.Max(LogicalToDeviceUnits(26),LogicalToDeviceUnits(imageSize+8));}
    private void ThemeChanged(object? sender,EventArgs e)=>ApplyTheme();
    private void ApplyTheme(){var theme=RTThemeManager.Current;BackColor=theme.Surface;ForeColor=theme.Text;Invalidate();}

    protected override void OnDpiChangedAfterParent(EventArgs e){base.OnDpiChangedAfterParent(e);UpdateMetrics();}

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if(e.Index<0||e.Index>=Items.Count)return;var item=(RTImageComboItem)Items[e.Index];var theme=RTThemeManager.Current;
        bool selected=(e.State&DrawItemState.Selected)!=0;Color back=selected?RTRenderer.Blend(theme.Surface,theme.Accent,.18):theme.Surface;
        using(var brush=new SolidBrush(back))e.Graphics.FillRectangle(brush,e.Bounds);

        int px=LogicalToDeviceUnits(imageSize),gap=LogicalToDeviceUnits(7),pad=LogicalToDeviceUnits(6);
        bool rtl=RightToLeft==RightToLeft.Yes;var imageRect=rtl
            ?new Rectangle(e.Bounds.Right-pad-px,e.Bounds.Top+(e.Bounds.Height-px)/2,px,px)
            :new Rectangle(e.Bounds.Left+pad,e.Bounds.Top+(e.Bounds.Height-px)/2,px,px);
        if(item.Image is not null)e.Graphics.DrawImage(item.Image,imageRect);
        else if(item.Accent is Color accent)
        {
            using var brush=new SolidBrush(accent);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;e.Graphics.FillEllipse(brush,imageRect);
        }

        int textLeft=rtl?e.Bounds.Left+pad:imageRect.Right+gap;
        int textRight=rtl?imageRect.Left-gap:e.Bounds.Right-pad;
        var textRect=Rectangle.FromLTRB(textLeft,e.Bounds.Top,textRight,e.Bounds.Bottom);
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|(rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
        TextRenderer.DrawText(e.Graphics,item.Caption,e.Font??Font,textRect,Enabled?theme.Text:SystemColors.GrayText,flags);
        if((e.State&DrawItemState.Focus)!=0)ControlPaint.DrawFocusRectangle(e.Graphics,e.Bounds);
    }

    protected override void Dispose(bool disposing){if(disposing)RTThemeManager.Changed-=ThemeChanged;base.Dispose(disposing);}
}
