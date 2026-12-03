using System.Globalization;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public sealed record RTLookupOption(object Key,string Caption);
public static class RTRepositoryEditors
{
    public static DataGridViewColumn Text(string key,string caption,Type type)=>new DataGridViewTextBoxColumn{Name=key,HeaderText=caption,ValueType=type,SortMode=DataGridViewColumnSortMode.Programmatic};
    public static DataGridViewColumn Numeric(string key,string caption,int decimals=2)
    {
        if(decimals is <0 or >28)throw new ArgumentOutOfRangeException(nameof(decimals));
        return new DataGridViewTextBoxColumn{Name=key,HeaderText=caption,ValueType=typeof(decimal),DefaultCellStyle=new DataGridViewCellStyle{Format="N"+decimals.ToString(CultureInfo.InvariantCulture),Alignment=DataGridViewContentAlignment.MiddleRight},SortMode=DataGridViewColumnSortMode.Programmatic};
    }
    public static DataGridViewColumn Check(string key,string caption,bool nullable=false)=>new DataGridViewCheckBoxColumn{Name=key,HeaderText=caption,ThreeState=nullable,ValueType=nullable?typeof(bool?):typeof(bool),SortMode=DataGridViewColumnSortMode.Programmatic};
    public static DataGridViewColumn Lookup(string key,string caption,Type type,IEnumerable<RTLookupOption> values)
    {
        var data=values.ToArray();if(data.Any(x=>x.Key is null||!type.IsInstanceOfType(x.Key))||data.Select(x=>x.Key).Distinct().Count()!=data.Length)throw new ArgumentException("Unique typed lookup keys required.");
        return new DataGridViewComboBoxColumn{Name=key,HeaderText=caption,ValueType=type,DataSource=data,ValueMember=nameof(RTLookupOption.Key),DisplayMember=nameof(RTLookupOption.Caption),DisplayStyle=DataGridViewComboBoxDisplayStyle.DropDownButton,SortMode=DataGridViewColumnSortMode.Programmatic};
    }
    public static DataGridViewColumn Date(string key,string caption)=>new RTDateGridColumn{Name=key,HeaderText=caption,ValueType=typeof(DateTime),SortMode=DataGridViewColumnSortMode.Programmatic};
    public static DataGridViewColumn Image(string key,string caption,DataGridViewImageCellLayout layout=DataGridViewImageCellLayout.Zoom)=>new DataGridViewImageColumn{Name=key,HeaderText=caption,ValueType=typeof(Image),ImageLayout=layout,SortMode=DataGridViewColumnSortMode.NotSortable};
    public static DataGridViewColumn Button(string key,string caption,string buttonText)=>new DataGridViewButtonColumn{Name=key,HeaderText=caption,Text=buttonText,UseColumnTextForButtonValue=true,SortMode=DataGridViewColumnSortMode.NotSortable};
    public static DataGridViewColumn Link(string key,string caption)=>new DataGridViewLinkColumn{Name=key,HeaderText=caption,TrackVisitedState=false,UseColumnTextForLinkValue=false,SortMode=DataGridViewColumnSortMode.Programmatic};
    public static DataGridViewColumn Progress(string key,string caption,int minimum=0,int maximum=100)
    {
        if(maximum<=minimum)throw new ArgumentOutOfRangeException(nameof(maximum));
        return new RTProgressGridColumn(minimum,maximum){Name=key,HeaderText=caption,ValueType=typeof(int),SortMode=DataGridViewColumnSortMode.Programmatic};
    }
}
public sealed class RTDateGridColumn:DataGridViewColumn
{
    public RTDateGridColumn():base(new RTDateGridCell()){}
    public override object Clone(){var clone=(RTDateGridColumn)base.Clone();return clone;}
}
public sealed class RTDateGridCell:DataGridViewTextBoxCell
{
    public override Type EditType=>typeof(RTDateGridEditingControl);
    public override Type ValueType=>typeof(DateTime);
    public override object DefaultNewRowValue=>DateTime.Today;
    public override void InitializeEditingControl(int rowIndex,object initialFormattedValue,DataGridViewCellStyle dataGridViewCellStyle)
    {
        base.InitializeEditingControl(rowIndex,initialFormattedValue,dataGridViewCellStyle);
        if(DataGridView?.EditingControl is RTDateGridEditingControl editor)
            editor.Value=Value is DateTime d?d:DateTime.Today;
    }
}
public sealed class RTDateGridEditingControl:DateTimePicker,IDataGridViewEditingControl
{
    private DataGridView? grid;private bool changed;private int rowIndex;
    public RTDateGridEditingControl(){Format=DateTimePickerFormat.Custom;CustomFormat="yyyy/MM/dd";}
    public object EditingControlFormattedValue{get=>RTCalendar.Format(Value);set{if(value is string s&&RTCalendar.TryParse(s,out var d))Value=d;}}
    public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context)=>Value;
    public void ApplyCellStyleToEditingControl(DataGridViewCellStyle style){Font=style.Font;CalendarForeColor=style.ForeColor;CalendarMonthBackground=style.BackColor;}
    public int EditingControlRowIndex{get=>rowIndex;set=>rowIndex=value;}
    public bool EditingControlWantsInputKey(Keys keyData,bool dataGridViewWantsInputKey)=>keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageDown or Keys.PageUp||!dataGridViewWantsInputKey;
    public void PrepareEditingControlForEdit(bool selectAll){}
    public bool RepositionEditingControlOnValueChange=>false;
    public DataGridView? EditingControlDataGridView{get=>grid;set=>grid=value;}
    public bool EditingControlValueChanged{get=>changed;set=>changed=value;}
    public Cursor EditingPanelCursor=>Cursors.Default;
    protected override void OnValueChanged(EventArgs eventargs){changed=true;grid?.NotifyCurrentCellDirty(true);base.OnValueChanged(eventargs);}
}

public sealed class RTProgressGridColumn:DataGridViewColumn
{
    public int Minimum{get;}public int Maximum{get;}
    public RTProgressGridColumn(int minimum=0,int maximum=100):base(new RTProgressGridCell(minimum,maximum)){Minimum=minimum;Maximum=maximum;}
    public override object Clone()=>base.Clone();
}
public sealed class RTProgressGridCell:DataGridViewTextBoxCell
{
    private readonly int minimum,maximum;
    public RTProgressGridCell(int minimum,int maximum){this.minimum=minimum;this.maximum=maximum;}
    protected override void Paint(Graphics graphics,Rectangle clipBounds,Rectangle cellBounds,int rowIndex,DataGridViewElementStates cellState,object? value,object? formattedValue,string? errorText,DataGridViewCellStyle cellStyle,DataGridViewAdvancedBorderStyle advancedBorderStyle,DataGridViewPaintParts paintParts)
    {
        base.Paint(graphics,clipBounds,cellBounds,rowIndex,cellState,value,formattedValue,errorText,cellStyle,advancedBorderStyle,paintParts & ~DataGridViewPaintParts.ContentForeground);
        if(value is null||value==DBNull.Value)return;
        double number;try{number=Convert.ToDouble(value,System.Globalization.CultureInfo.InvariantCulture);}catch{return;}
        double fraction=Math.Clamp((number-minimum)/(maximum-minimum),0,1);
        var inner=Rectangle.Inflate(cellBounds,-5,-7);if(inner.Width<=0||inner.Height<=0)return;
        using var track=new SolidBrush(RTThemeManager.Profile.Palette.SurfaceAlt);graphics.FillRectangle(track,inner);
        var fill=new Rectangle(inner.X,inner.Y,(int)Math.Round(inner.Width*fraction),inner.Height);
        if(fill.Width>0){using var accent=new SolidBrush(RTThemeManager.Current.Accent);graphics.FillRectangle(accent,fill);}
        TextRenderer.DrawText(graphics,$"{number:0.#}%",cellStyle.Font??DataGridView?.Font??Control.DefaultFont,inner,cellStyle.ForeColor,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    }
}