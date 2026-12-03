using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Grid;
public interface IRTGridSource
{
    int RowCount { get; }
    object? GetValue(int row, string column);
}
public sealed record RTGridColumn(string Key,string Caption,Type ValueType,int Width=120)
{
    public int MinimumWidth{get;init;}=20;
    public bool Visible{get;init;}=true;
    public bool Frozen{get;init;}
    public bool ReadOnly{get;init;}=true;
    public bool Resizable{get;init;}=true;
    public bool AllowSort{get;init;}=true;
    public string? Format{get;init;}
    public object? NullValue{get;init;}
    public string? ToolTipText{get;init;}
    public DataGridViewContentAlignment Alignment{get;init;}=DataGridViewContentAlignment.MiddleLeft;
    public DataGridViewContentAlignment HeaderAlignment{get;init;}=DataGridViewContentAlignment.MiddleLeft;
}
[Designer("RTControlDesigner")]
public class RTGridControl : DataGridView
{
    private IRTGridSource? source;
    private readonly Dictionary<string,RTGridColumn> definitions=new(StringComparer.Ordinal);
    private bool alternatingRows=true;
    private bool modernGridLines=true;
    private int rowHeight=-1;
    private int headerHeight=-1;
    private Font? headerFont;

    [DefaultValue(true)]public bool AlternatingRows{get=>alternatingRows;set{alternatingRows=value;ApplyTheme();}}
    [DefaultValue(true)]public bool ModernGridLines{get=>modernGridLines;set{modernGridLines=value;ApplyTheme();}}
    [DefaultValue(-1)]public int RowHeight{get=>rowHeight;set{if(value!= -1&&value<18)throw new ArgumentOutOfRangeException(nameof(value));rowHeight=value;ApplyTheme();}}
    [DefaultValue(-1)]public int HeaderHeight{get=>headerHeight;set{if(value!= -1&&value<18)throw new ArgumentOutOfRangeException(nameof(value));headerHeight=value;ApplyTheme();}}

    public RTGridControl()
    {
        VirtualMode=true;ReadOnly=true;AllowUserToAddRows=false;AllowUserToDeleteRows=false;
        AllowUserToOrderColumns=true;AutoGenerateColumns=false;RowHeadersVisible=false;
        AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.None;
        SelectionMode=DataGridViewSelectionMode.FullRowSelect;DoubleBuffered=true;
        BorderStyle=BorderStyle.None;CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;
        ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        CellValueNeeded+=OnValueNeeded;CellFormatting+=OnFormat;
        RTThemeManager.Changed+=ThemeChanged;RTCalendar.Changed+=CalendarChanged;ApplyTheme();
    }
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IRTGridSource? Source=>source;
    public void SetSource(IRTGridSource data,IEnumerable<RTGridColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(data);ArgumentNullException.ThrowIfNull(columns);
        var specs=columns.ToArray();
        if(specs.Any(c=>string.IsNullOrWhiteSpace(c.Key)||c.Width<5||c.MinimumWidth<5||c.Width<c.MinimumWidth||c.ValueType is null)||specs.Select(c=>c.Key).Distinct(StringComparer.Ordinal).Count()!=specs.Length)throw new ArgumentException("Invalid column definitions.",nameof(columns));
        if(data.RowCount<0)throw new ArgumentOutOfRangeException(nameof(data));
        SuspendLayout();
        try
        {
            RowCount=0;Columns.Clear();definitions.Clear();source=data;
            foreach(var spec in specs)
            {
                definitions.Add(spec.Key,spec);
                var style=new DataGridViewCellStyle{Alignment=spec.Alignment};
                if(!string.IsNullOrWhiteSpace(spec.Format))style.Format=spec.Format;
                if(spec.NullValue is not null)style.NullValue=spec.NullValue;
                var headerStyle=new DataGridViewCellStyle{Alignment=spec.HeaderAlignment};
                var column=new DataGridViewTextBoxColumn{
                    Name=spec.Key,HeaderText=spec.Caption,ValueType=spec.ValueType,Width=spec.Width,MinimumWidth=spec.MinimumWidth,
                    Visible=spec.Visible,ReadOnly=spec.ReadOnly,Resizable=spec.Resizable?DataGridViewTriState.True:DataGridViewTriState.False,
                    ToolTipText=spec.ToolTipText??string.Empty,DefaultCellStyle=style,SortMode=spec.AllowSort?DataGridViewColumnSortMode.Programmatic:DataGridViewColumnSortMode.NotSortable
                };
                column.HeaderCell.Style=headerStyle;Columns.Add(column);
            }
            if(Columns.Count>0){RowCount=data.RowCount;foreach(var spec in specs.Where(x=>x.Frozen))Columns[spec.Key]!.Frozen=true;}
        }
        finally{ResumeLayout();}
    }
    public void ReplaceColumn(string key,DataGridViewColumn replacement)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        if(!definitions.TryGetValue(key,out var definition))throw new ArgumentException("Unknown column.",nameof(key));
        var old=Columns[key]??throw new ArgumentException("Unknown column.",nameof(key));
        int index=old.Index,display=old.DisplayIndex;bool visible=old.Visible,frozen=old.Frozen,readOnly=old.ReadOnly;
        replacement.Name=key;replacement.HeaderText=string.IsNullOrEmpty(replacement.HeaderText)?definition.Caption:replacement.HeaderText;
        replacement.ValueType??=definition.ValueType;replacement.Width=old.Width;replacement.Visible=visible;replacement.ReadOnly=readOnly;
        Columns.RemoveAt(index);Columns.Insert(index,replacement);replacement.DisplayIndex=Math.Min(display,Columns.Count-1);replacement.Frozen=frozen;
        InvalidateColumn(index);
    }
    public void RefreshRows(){if(source is not null&&Columns.Count>0){RowCount=source.RowCount;Invalidate();}}
    public void SetColumnVisible(string key,bool visible){var c=Columns[key]??throw new ArgumentException("Unknown column.",nameof(key));c.Visible=visible;}
    public void SetColumnFrozen(string key,bool frozen){var c=Columns[key]??throw new ArgumentException("Unknown column.",nameof(key));c.Frozen=frozen;}
    public bool ShowColumnManager(IWin32Window? owner=null)=>RTGridColumnManager.Show(owner,this);
    public void ShowColumnChooser(IWin32Window? owner=null)
    {
        using var form=new Form{Text="Columns",StartPosition=FormStartPosition.CenterParent,Width=300,Height=400,MinimizeBox=false,MaximizeBox=false};
        var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true};
        var cols=Columns.Cast<DataGridViewColumn>().OrderBy(c=>c.DisplayIndex).ToArray();
        foreach(var c in cols)list.Items.Add(c.HeaderText,c.Visible);
        var ok=new Button{Text=RTLocalization.Text("Common.Apply","Apply"),Dock=DockStyle.Bottom,DialogResult=DialogResult.OK};form.Controls.Add(list);form.Controls.Add(ok);form.AcceptButton=ok;RTGridUi.ApplyDialog(form);
        if(form.ShowDialog(owner??this)==DialogResult.OK)for(int i=0;i<cols.Length;i++)cols[i].Visible=list.GetItemChecked(i);
    }
    private void OnValueNeeded(object? sender,DataGridViewCellValueEventArgs e)
    {if(source is not null&&e.RowIndex>=0&&e.RowIndex<source.RowCount&&e.ColumnIndex>=0)e.Value=source.GetValue(e.RowIndex,Columns[e.ColumnIndex].Name);}
    private void OnFormat(object? sender,DataGridViewCellFormattingEventArgs e)
    {if(e.Value is DateTime date){e.Value=RTCalendar.Format(date);e.FormattingApplied=true;}else if(e.Value is DateOnly day){e.Value=RTCalendar.Format(day.ToDateTime(TimeOnly.MinValue));e.FormattingApplied=true;}}
    protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
    {
        if(keyData==(Keys.Control|Keys.C)){RTGridClipboard.Copy(this,includeHeaders:false);return true;}
        if(keyData==(Keys.Control|Keys.Shift|Keys.C)){RTGridClipboard.Copy(this,includeHeaders:true);return true;}
        if(keyData==(Keys.Control|Keys.A)){SelectAll();return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }
    protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);if(!IsDisposed&&IsHandleCreated)ApplyTheme();}
    private void CalendarChanged(object? s,EventArgs e)=>Invalidate();
    private void ThemeChanged(object? s,EventArgs e)=>ApplyTheme();
    private void ApplyTheme()
    {
        var t=RTThemeManager.Current;var p=RTThemeManager.Profile;BackgroundColor=t.Surface;GridColor=modernGridLines?t.Border:t.Surface;EnableHeadersVisualStyles=false;
        RowTemplate.Height=rowHeight>0?rowHeight:Math.Max(28,p.Metrics.ControlHeight);
        ColumnHeadersHeight=headerHeight>0?headerHeight:Math.Max(32,p.Metrics.ControlHeight+2);
        CellBorderStyle=modernGridLines?DataGridViewCellBorderStyle.SingleHorizontal:DataGridViewCellBorderStyle.None;
        DefaultCellStyle.BackColor=t.Surface;DefaultCellStyle.ForeColor=t.Text;DefaultCellStyle.SelectionBackColor=RTRenderer.Blend(t.Accent,t.Surface,.08);DefaultCellStyle.SelectionForeColor=t.AccentText;
        DefaultCellStyle.Padding=new Padding(Math.Max(4,p.Metrics.Spacing/2),2,Math.Max(4,p.Metrics.Spacing/2),2);
        AlternatingRowsDefaultCellStyle.BackColor=alternatingRows?p.Palette.SurfaceAlt:t.Surface;AlternatingRowsDefaultCellStyle.ForeColor=t.Text;
        ColumnHeadersDefaultCellStyle.BackColor=p.Palette.SurfaceAlt;ColumnHeadersDefaultCellStyle.ForeColor=t.Text;
        var oldHeaderFont=headerFont;headerFont=new Font(Font,FontStyle.Bold);ColumnHeadersDefaultCellStyle.Font=headerFont;oldHeaderFont?.Dispose();
        ColumnHeadersDefaultCellStyle.Padding=new Padding(Math.Max(4,p.Metrics.Spacing/2));ColumnHeadersDefaultCellStyle.SelectionBackColor=t.Surface;ColumnHeadersDefaultCellStyle.SelectionForeColor=t.Text;
        Invalidate();
    }
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;RTCalendar.Changed-=CalendarChanged;headerFont?.Dispose();headerFont=null;}base.Dispose(disposing);}
}