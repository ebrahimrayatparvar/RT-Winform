using System.ComponentModel;
namespace RT.WinForms.Controls;
public class RTCheckedComboBox:UserControl
{
    private readonly RTRoundedTextEdit display=new(){Dock=DockStyle.Fill,ReadOnly=true};
    private readonly RTButton arrow=new(){Dock=DockStyle.Right,Width=36,Text="▼",VisualStyle=RTButtonStyle.Outline};
    private RTLookupItem[] items=Array.Empty<RTLookupItem>();
    private readonly HashSet<object> selected=new();
    public RTCheckedComboBox(){Height=36;Controls.Add(display);Controls.Add(arrow);arrow.Click+=(_,_)=>Open();}
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public IReadOnlyList<object> SelectedKeys=>items.Where(i=>selected.Contains(i.Key)).Select(i=>i.Key).ToArray();
    public event EventHandler? SelectedKeysChanged;
    public void SetItems(IEnumerable<RTLookupItem> values){var list=values.ToArray();if(list.Any(i=>i.Key is null)||list.Select(i=>i.Key).Distinct().Count()!=list.Length)throw new ArgumentException("Unique keys required.");items=list;SetSelectedKeys(selected.ToArray());}
    public void SetSelectedKeys(IEnumerable<object> keys){var next=keys.ToHashSet();next.IntersectWith(items.Select(i=>i.Key));bool changed=!selected.SetEquals(next);selected.Clear();selected.UnionWith(next);display.Text=string.Join(", ",items.Where(i=>selected.Contains(i.Key)).Select(i=>i.Caption));if(changed)SelectedKeysChanged?.Invoke(this,EventArgs.Empty);}
    private void Open(){using var f=new Form{Text="Select items",Width=360,Height=420,StartPosition=FormStartPosition.CenterParent};var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,DisplayMember=nameof(RTLookupItem.Caption)};foreach(var i in items)list.Items.Add(i,selected.Contains(i.Key));var ok=new RTButton{Text="Apply",Dock=DockStyle.Bottom,DialogResult=DialogResult.OK};f.Controls.Add(list);f.Controls.Add(ok);f.AcceptButton=ok;if(f.ShowDialog(this)==DialogResult.OK)SetSelectedKeys(list.CheckedItems.Cast<RTLookupItem>().Select(i=>i.Key));}
}
public class RTMultiSelectEdit:RTCheckedComboBox{}
public class RTSearchLookupEdit:RTLookupEdit{}