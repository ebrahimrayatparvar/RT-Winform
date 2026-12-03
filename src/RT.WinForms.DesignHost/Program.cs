using RT.WinForms.Design;
using RT.WinForms.Navigation;
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var form=new RTForm{Text="RT WinForms Design Host",Width=980,Height=680,StartPosition=FormStartPosition.CenterScreen};
        var search=new TextBox{Dock=DockStyle.Top,PlaceholderText="Search component..."};
        var split=new SplitContainer{Dock=DockStyle.Fill,SplitterDistance=360};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTDesignComponent.Name)};
        var preview=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(24)};
        split.Panel1.Controls.Add(list);split.Panel2.Controls.Add(preview);form.Controls.Add(split);form.Controls.Add(search);
        void RefreshList(){var text=search.Text.Trim();list.Items.Clear();list.Items.AddRange(RTDesignCatalog.Components.Where(x=>text.Length==0||x.Name.Contains(text,StringComparison.OrdinalIgnoreCase)||x.Category.Contains(text,StringComparison.OrdinalIgnoreCase)).Cast<object>().ToArray());}
        void ShowPreview()
        {
            while(preview.Controls.Count>0)preview.Controls[0].Dispose();
            if(list.SelectedItem is not RTDesignComponent item)return;
            try
            {
                if(Activator.CreateInstance(item.Type) is not Control control)throw new InvalidOperationException("The selected type is not a Control.");
                control.Name="preview"+item.Name;control.Location=new Point(24,24);
                if(control.Width<120)control.Width=240;if(control.Height<32)control.Height=40;
                RTDesignPresets.ApplyStandardSize(control);preview.Controls.Add(control);
                var label=new Label{Text=item.Category+" / "+item.Name+" — "+item.Description,AutoSize=true,Location=new Point(24,control.Bottom+24)};preview.Controls.Add(label);
            }
            catch(Exception ex){preview.Controls.Add(new Label{Text=ex.Message,AutoSize=true,ForeColor=Color.Firebrick});}
        }
        search.TextChanged+=(_,_)=>RefreshList();list.SelectedIndexChanged+=(_,_)=>ShowPreview();RefreshList();
        string? requested=args.FirstOrDefault();if(requested is not null){int i=RTDesignCatalog.Components.ToList().FindIndex(x=>x.Name.Equals(requested,StringComparison.OrdinalIgnoreCase)||x.Type.FullName==requested);if(i>=0)list.SelectedIndex=i;}
        Application.Run(form);
    }
}
