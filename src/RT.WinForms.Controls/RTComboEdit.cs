using System.ComponentModel;
using RT.WinForms.Core;
namespace RT.WinForms.Controls;
public sealed record RTComboItem(object? Value,string Text);
[DefaultEvent(nameof(SelectedValueChanged))]
public class RTComboEdit:UserControl
{
    private readonly RTRoundedTextEdit editor=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton arrow=new(){Dock=DockStyle.Right,Width=36,Text="▼",VisualStyle=RTButtonStyle.Outline};
    private RTComboItem[] items=Array.Empty<RTComboItem>();
    private object? selected;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue{get=>selected;set{if(Equals(selected,value))return;selected=value;RefreshText();SelectedValueChanged?.Invoke(this,EventArgs.Empty);}}
    [DefaultValue(false)]public bool AllowNull{get;set;}
    public event EventHandler? SelectedValueChanged;
    public RTComboEdit(){Height=36;Controls.Add(editor);Controls.Add(arrow);arrow.Click+=(_,_)=>Open();}
    public void SetItems(IEnumerable<RTComboItem> values){items=values.ToArray();if(items.Select(x=>x.Value).Distinct().Count()!=items.Length)throw new ArgumentException("Values must be unique.");if(!AllowNull&&items.Length>0&&!items.Any(x=>Equals(x.Value,selected)))selected=items[0].Value;RefreshText();}
    private void RefreshText()=>editor.Text=items.FirstOrDefault(x=>Equals(x.Value,selected))?.Text??"";
    private void Open()
    {
        using var form=new Form{Text="Select",StartPosition=FormStartPosition.CenterParent,Width=Math.Max(260,Width+30),Height=340,FormBorderStyle=FormBorderStyle.SizableToolWindow};
        var search=new RTRoundedTextEdit{Dock=DockStyle.Top,PlaceholderText="Search..."};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTComboItem.Text)};
        void Refresh(){list.Items.Clear();list.Items.AddRange(items.Where(x=>x.Text.Contains(search.Text,StringComparison.CurrentCultureIgnoreCase)).Cast<object>().ToArray());if(list.Items.Count>0)list.SelectedIndex=Math.Max(0,Array.FindIndex(items,x=>Equals(x.Value,selected)));}
        search.TextChanged+=(_,_)=>Refresh();list.DoubleClick+=(_,_)=>{if(list.SelectedItem is RTComboItem item){SelectedValue=item.Value;form.Close();}};
        form.Controls.Add(list);form.Controls.Add(search);Refresh();form.ShowDialog(this);
    }
}