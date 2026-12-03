namespace RT.WinForms.Controls;
public class RTLayoutControl:RTTableLayoutPanel
{
    public RTLayoutControl(){ColumnCount=2;RowCount=0;AutoScroll=true;GrowStyle=TableLayoutPanelGrowStyle.AddRows;ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,140));ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));}
    public void AddField(string caption,Control editor)
    {
        int row=RowCount++;RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var label=new RTLabel{Text=caption,Anchor=AnchorStyles.Left,Margin=new Padding(8)};
        editor.Anchor=AnchorStyles.Left|AnchorStyles.Right;
        Controls.Add(label,0,row);Controls.Add(editor,1,row);
    }
}