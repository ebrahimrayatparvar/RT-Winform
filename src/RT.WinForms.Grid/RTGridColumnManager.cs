using RT.WinForms.Core;

namespace RT.WinForms.Grid;

public static class RTGridColumnManager
{
    private sealed class Item
    {
        public required DataGridViewColumn Column;
        public bool Visible;
        public bool Frozen;
        public int Width;
        public override string ToString()=>Column.HeaderText;
    }

    public static bool Show(IWin32Window? owner,RTGridControl grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var items=grid.Columns.Cast<DataGridViewColumn>().OrderBy(c=>c.DisplayIndex)
            .Select(c=>new Item{Column=c,Visible=c.Visible,Frozen=c.Frozen,Width=c.Width}).ToList();

        using var form=new Form{
            Text=RTLocalization.Text("Grid.ColumnManager","Column Manager"),
            StartPosition=FormStartPosition.CenterParent,Width=620,Height=500,
            MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.SizableToolWindow
        };
        var list=new CheckedListBox{Dock=DockStyle.Fill,CheckOnClick=true,IntegralHeight=false};
        foreach(var item in items)list.Items.Add(item,item.Visible);

        var right=new TableLayoutPanel{Dock=DockStyle.Right,Width=210,ColumnCount=1,RowCount=9,Padding=new Padding(8)};
        right.RowStyles.Clear();for(int i=0;i<8;i++)right.RowStyles.Add(new RowStyle(SizeType.AutoSize));right.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var up=new Button{Text=RTLocalization.Text("Common.Up","Up"),Dock=DockStyle.Top};
        var down=new Button{Text=RTLocalization.Text("Common.Down","Down"),Dock=DockStyle.Top};
        var frozen=new CheckBox{Text=RTLocalization.Text("Grid.Frozen","Frozen"),AutoSize=true};
        var widthLabel=new Label{Text=RTLocalization.Text("Grid.Width","Width"),AutoSize=true};
        var width=new NumericUpDown{Minimum=20,Maximum=4000,Value=120,Dock=DockStyle.Top};
        var all=new Button{Text=RTLocalization.Text("Grid.ShowAll","Show all"),Dock=DockStyle.Top};
        var none=new Button{Text=RTLocalization.Text("Grid.HideAll","Hide all"),Dock=DockStyle.Top};
        var reset=new Button{Text=RTLocalization.Text("Common.Reset","Reset"),Dock=DockStyle.Top};
        right.Controls.Add(up);right.Controls.Add(down);right.Controls.Add(frozen);right.Controls.Add(widthLabel);right.Controls.Add(width);right.Controls.Add(all);right.Controls.Add(none);right.Controls.Add(reset);

        var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=48,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(8,6,8,6),WrapContents=false};
        var apply=new Button{Text=RTLocalization.Text("Common.Apply","Apply"),DialogResult=DialogResult.OK,Width=100};
        var cancel=new Button{Text=RTLocalization.Text("Common.Cancel","Cancel"),DialogResult=DialogResult.Cancel,Width=100};
        buttons.Controls.Add(apply);buttons.Controls.Add(cancel);
        form.Controls.Add(list);form.Controls.Add(right);form.Controls.Add(buttons);form.AcceptButton=apply;form.CancelButton=cancel;

        bool syncing=false;
        void SyncSelection()
        {
            if(list.SelectedIndex<0)return;syncing=true;
            try{var item=(Item)list.Items[list.SelectedIndex]!;frozen.Checked=item.Frozen;width.Value=Math.Clamp(item.Width,(int)width.Minimum,(int)width.Maximum);}
            finally{syncing=false;}
        }
        void PersistCurrent()
        {
            if(syncing||list.SelectedIndex<0)return;var item=(Item)list.Items[list.SelectedIndex]!;
            item.Frozen=frozen.Checked;item.Width=(int)width.Value;
        }
        void Move(int delta)
        {
            int index=list.SelectedIndex,target=index+delta;if(index<0||target<0||target>=list.Items.Count)return;
            PersistCurrent();var item=(Item)list.Items[index]!;bool check=list.GetItemChecked(index);
            list.Items.RemoveAt(index);list.Items.Insert(target,item);list.SetItemChecked(target,check);list.SelectedIndex=target;
        }

        list.SelectedIndexChanged+=(_,_)=>SyncSelection();
        list.ItemCheck+=(_,e)=>{if(e.Index>=0)items.First(x=>ReferenceEquals(x,list.Items[e.Index])).Visible=e.NewValue==CheckState.Checked;};
        frozen.CheckedChanged+=(_,_)=>PersistCurrent();width.ValueChanged+=(_,_)=>PersistCurrent();
        up.Click+=(_,_)=>Move(-1);down.Click+=(_,_)=>Move(1);
        all.Click+=(_,_)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,true);};
        none.Click+=(_,_)=>{for(int i=0;i<list.Items.Count;i++)list.SetItemChecked(i,false);};
        reset.Click+=(_,_)=>{
            list.Items.Clear();
            items.Clear();
            foreach(DataGridViewColumn c in grid.Columns.Cast<DataGridViewColumn>().OrderBy(c=>c.Index))
            {
                var definition=new Item{Column=c,Visible=true,Frozen=false,Width=Math.Max(c.MinimumWidth,120)};
                items.Add(definition);list.Items.Add(definition,true);
            }
            if(list.Items.Count>0)list.SelectedIndex=0;
        };
        if(list.Items.Count>0)list.SelectedIndex=0;

        RTGridUi.ApplyDialog(form);
        if(form.ShowDialog(owner??grid)!=DialogResult.OK)return false;
        PersistCurrent();

        var ordered=list.Items.Cast<Item>().ToList();
        if(ordered.All(x=>!x.Visible)&&ordered.Count>0)ordered[0].Visible=true;
        grid.SuspendLayout();
        try
        {
            foreach(DataGridViewColumn c in grid.Columns)c.Frozen=false;
            var normalized=ordered.Where(x=>x.Frozen).Concat(ordered.Where(x=>!x.Frozen)).ToList();
            for(int i=0;i<normalized.Count;i++)normalized[i].Column.DisplayIndex=i;
            foreach(var item in normalized)
            {
                item.Column.Width=Math.Clamp(item.Width,item.Column.MinimumWidth,4000);
                item.Column.Visible=item.Visible;
            }
            foreach(var item in normalized.Where(x=>x.Frozen&&x.Visible))item.Column.Frozen=true;
        }
        finally{grid.ResumeLayout();grid.Invalidate();}
        return true;
    }
}
