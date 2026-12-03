using System.ComponentModel;
using System.Globalization;
using RT.WinForms.Core;

namespace RT.WinForms.Controls;

public sealed record RTGridLookupColumn(string Key,string Caption,int Width=120);
public sealed record RTGridLookupItem(object Key,IReadOnlyDictionary<string,object?> Values,string? Caption=null);

[DefaultEvent(nameof(ValueChanged))]
public class RTGridLookupEdit:UserControl
{
    private readonly RTRoundedTextEdit display=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton button=new(){Dock=DockStyle.Right,Width=38,Text="▼",VisualStyle=RTButtonStyle.Outline};
    private RTGridLookupItem[] items=Array.Empty<RTGridLookupItem>();
    private RTGridLookupColumn[] columns=Array.Empty<RTGridLookupColumn>();
    private string[] searchColumns=Array.Empty<string>();
    private object? value;
    private string displayColumn="";

    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? Value
    {
        get=>value;
        set
        {
            object? next=value;if(next is not null&&!items.Any(x=>Equals(x.Key,next)))next=null;
            if(Equals(this.value,next))return;this.value=next;RefreshCaption();ValueChanged?.Invoke(this,EventArgs.Empty);
        }
    }

    [DefaultValue("")]
    public string DisplayColumn
    {
        get=>displayColumn;
        set
        {
            string next=value??string.Empty;if(displayColumn==next)return;displayColumn=next;
            if(columns.Length>0&&!columns.Any(x=>x.Key==displayColumn))displayColumn=columns[0].Key;RefreshCaption();
        }
    }
    [DefaultValue(640)]public int PopupWidth{get;set;}=640;
    [DefaultValue(480)]public int PopupHeight{get;set;}=480;
    [DefaultValue(true)]public bool AllowClear{get;set;}=true;
    public event EventHandler? ValueChanged;

    public RTGridLookupEdit(){Height=36;Width=260;Controls.Add(display);Controls.Add(button);button.Click+=(_,_)=>Open();}

    public void SetItems(IEnumerable<RTGridLookupItem> values,IEnumerable<RTGridLookupColumn> definitions,IEnumerable<string>? searchableColumns=null)
    {
        ArgumentNullException.ThrowIfNull(values);ArgumentNullException.ThrowIfNull(definitions);
        var next=values.ToArray();var specs=definitions.ToArray();
        if(specs.Length==0||specs.Any(x=>string.IsNullOrWhiteSpace(x.Key)||string.IsNullOrWhiteSpace(x.Caption)||x.Width<30)||specs.Select(x=>x.Key).Distinct(StringComparer.Ordinal).Count()!=specs.Length)
            throw new ArgumentException("Grid lookup columns require unique keys, captions and valid widths.",nameof(definitions));
        if(next.Any(x=>x.Key is null)||next.Select(x=>x.Key).Distinct().Count()!=next.Length)throw new ArgumentException("Grid lookup item keys must be non-null and unique.",nameof(values));
        if(next.Any(x=>x.Values is null||specs.Any(col=>!x.Values.ContainsKey(col.Key))))throw new ArgumentException("Every lookup item must provide all defined columns.",nameof(values));
        columns=specs;items=next;searchColumns=(searchableColumns??specs.Select(x=>x.Key)).Distinct(StringComparer.Ordinal).ToArray();
        if(searchColumns.Any(k=>!specs.Any(c=>c.Key==k)))throw new ArgumentException("Unknown searchable lookup column.",nameof(searchableColumns));
        if(string.IsNullOrWhiteSpace(DisplayColumn))DisplayColumn=specs[0].Key;
        if(!specs.Any(x=>x.Key==DisplayColumn))DisplayColumn=specs[0].Key;
        if(value is not null&&!items.Any(x=>Equals(x.Key,value)))value=null;RefreshCaption();
    }

    private void RefreshCaption()
    {
        var item=items.FirstOrDefault(x=>Equals(x.Key,value));if(item is null){display.Text="";return;}
        if(!string.IsNullOrWhiteSpace(item.Caption)){display.Text=item.Caption;return;}
        display.Text=item.Values.TryGetValue(DisplayColumn,out var raw)?Format(raw):"";
    }

    private void Open()
    {
        if(columns.Length==0)return;
        using var form=new Form{Text=RTLocalization.Text("Lookup.Select","Select item"),StartPosition=FormStartPosition.CenterParent,Width=Math.Max(360,PopupWidth),Height=Math.Max(280,PopupHeight),KeyPreview=true};
        RTSettings.ApplyTo(form);
        var search=new RTSearchBox{Dock=DockStyle.Top,PlaceholderText=RTLocalization.Text("Common.Search","Search")+"…"};
        var theme=RTThemeManager.Current;
        var grid=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToOrderColumns=true,AutoGenerateColumns=false,RowHeadersVisible=false,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,BackgroundColor=theme.Surface,BorderStyle=BorderStyle.None,GridColor=theme.Border,EnableHeadersVisualStyles=false};
        grid.DefaultCellStyle.BackColor=theme.Surface;grid.DefaultCellStyle.ForeColor=theme.Text;grid.DefaultCellStyle.SelectionBackColor=RTRenderer.Blend(theme.Surface,theme.Accent,.28);grid.DefaultCellStyle.SelectionForeColor=theme.Text;
        grid.ColumnHeadersDefaultCellStyle.BackColor=RTRenderer.Blend(theme.Surface,theme.Border,.25);grid.ColumnHeadersDefaultCellStyle.ForeColor=theme.Text;
        foreach(var col in columns)grid.Columns.Add(new DataGridViewTextBoxColumn{Name=col.Key,HeaderText=col.Caption,Width=col.Width,SortMode=DataGridViewColumnSortMode.Automatic});
        var buttons=new RTFlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft};
        var select=new RTButton{Text=RTLocalization.Text("Dialog.Select","Select"),DialogResult=DialogResult.OK};
        var clear=new RTButton{Text=RTLocalization.Text("Common.Clear","Clear"),VisualStyle=RTButtonStyle.Flat,Visible=AllowClear};
        var cancel=new RTButton{Text=RTLocalization.Text("Common.Cancel","Cancel"),VisualStyle=RTButtonStyle.Outline,DialogResult=DialogResult.Cancel};
        buttons.Controls.Add(select);buttons.Controls.Add(clear);buttons.Controls.Add(cancel);form.Controls.Add(grid);form.Controls.Add(search);form.Controls.Add(buttons);form.AcceptButton=select;form.CancelButton=cancel;

        void Reload()
        {
            string query=search.Query.Trim();var filtered=query.Length==0?items:items.Where(item=>searchColumns.Any(key=>item.Values.TryGetValue(key,out var v)&&Format(v).Contains(query,StringComparison.CurrentCultureIgnoreCase))).ToArray();
            grid.Rows.Clear();
            foreach(var item in filtered)
            {
                int row=grid.Rows.Add(columns.Select(col=>item.Values.TryGetValue(col.Key,out var v)?Format(v):"").ToArray());grid.Rows[row].Tag=item;
                if(value is not null&&Equals(item.Key,value))grid.Rows[row].Selected=true;
            }
            if(grid.Rows.Count>0&&grid.SelectedRows.Count==0)grid.Rows[0].Selected=true;
        }

        search.QueryChanged+=(_,_)=>Reload();grid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)form.DialogResult=DialogResult.OK;};
        clear.Click+=(_,_)=>{form.Tag="clear";form.DialogResult=DialogResult.OK;};form.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Escape){form.DialogResult=DialogResult.Cancel;form.Close();}};
        Reload();var result=form.ShowDialog(this);
        if(result==DialogResult.OK)
        {
            if(Equals(form.Tag,"clear"))Value=null;
            else if(grid.SelectedRows.Count>0&&grid.SelectedRows[0].Tag is RTGridLookupItem selected)Value=selected.Key;
        }
    }

    private static string Format(object? value)=>value switch
    {
        null=>string.Empty,
        DateTime date=>RTCalendar.Format(date),
        DateOnly date=>RTCalendar.Format(date.ToDateTime(TimeOnly.MinValue)),
        IFormattable formattable=>formattable.ToString(null,CultureInfo.CurrentCulture)??string.Empty,
        _=>Convert.ToString(value,CultureInfo.CurrentCulture)??string.Empty
    };
}
