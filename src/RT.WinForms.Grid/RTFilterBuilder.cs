using System.ComponentModel;
namespace RT.WinForms.Grid;
public class RTFilterBuilder:UserControl
{
    private readonly TreeView tree=new(){Dock=DockStyle.Fill};
    private readonly FlowLayoutPanel bar=new(){Dock=DockStyle.Top,Height=40,AutoScroll=true,WrapContents=false};
    private RTGridColumn[] columns=Array.Empty<RTGridColumn>();
    public RTFilterBuilder(){Controls.Add(tree);Controls.Add(bar);Add("AND group",()=>AddGroup(true));Add("OR group",()=>AddGroup(false));Add("Condition",AddCondition);Add("Remove",Remove);tree.Nodes.Add(new TreeNode("AND"){Tag=true});tree.SelectedNode=tree.Nodes[0];}
    public void SetColumns(IEnumerable<RTGridColumn> value)=>columns=value.ToArray();
    public event EventHandler? ExpressionChanged;
    [Browsable(false),DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public RTFilterExpression Expression=>ConvertNode(tree.Nodes[0]);
    private void Add(string caption,Action action){var b=new Button{Text=caption,AutoSize=true};b.Click+=(_,_)=>action();bar.Controls.Add(b);}
    private TreeNode ParentGroup(){var node=tree.SelectedNode??tree.Nodes[0];return node.Tag is bool?node:node.Parent??tree.Nodes[0];}
    private void AddGroup(bool all){var parent=ParentGroup();var n=new TreeNode(all?"AND":"OR"){Tag=all};parent.Nodes.Add(n);parent.Expand();tree.SelectedNode=n;ExpressionChanged?.Invoke(this,EventArgs.Empty);}
    private void AddCondition()
    {
        if(columns.Length==0)return;
        using var form=new Form{Text="Select column",Width=330,Height=140,StartPosition=FormStartPosition.CenterParent};
        var list=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=columns,DisplayMember=nameof(RTGridColumn.Caption)};
        var ok=new Button{Text="Next",Dock=DockStyle.Bottom,DialogResult=DialogResult.OK};form.Controls.Add(list);form.Controls.Add(ok);form.AcceptButton=ok;
        if(form.ShowDialog(this)!=DialogResult.OK||list.SelectedItem is not RTGridColumn column)return;
        if(!RTGridFilterDialog.TryEdit(this,column,null,out var filter)||filter is null)return;
        var parent=ParentGroup();parent.Nodes.Add(new TreeNode($"{column.Caption} {filter.Operator} {filter.Value}"){Tag=filter});parent.Expand();ExpressionChanged?.Invoke(this,EventArgs.Empty);
    }
    private void Remove(){var node=tree.SelectedNode;if(node?.Parent is null)return;node.Remove();ExpressionChanged?.Invoke(this,EventArgs.Empty);}
    private static RTFilterExpression ConvertNode(TreeNode node)=>node.Tag is RTFilter filter?new RTFilterCondition(filter):new RTFilterGroup(node.Tag is true,node.Nodes.Cast<TreeNode>().Select(ConvertNode).ToArray());
}