using System.Drawing.Imaging;
using RT.WinForms.Core;
using RT.WinForms.Design;
using RT.WinForms.Navigation;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if(TryRender(args))return;
        RunInteractive(args);
    }

    private static bool TryRender(string[] args)
    {
        string? component=Option(args,"--render");bool all=args.Contains("--render-all",StringComparer.OrdinalIgnoreCase);
        if(component is null&&!all)return false;
        string output=Option(args,"--output")??Path.Combine(Environment.CurrentDirectory,"artifacts","design-preview.png");
        string outputDir=Option(args,"--output-dir")??Path.Combine(Environment.CurrentDirectory,"artifacts","design-previews");
        int width=ParseInt(Option(args,"--width"),800,240,4096),height=ParseInt(Option(args,"--height"),500,180,4096);
        bool rtl=args.Contains("--rtl",StringComparer.OrdinalIgnoreCase);
        if(Enum.TryParse<RTSkin>(Option(args,"--skin"),true,out var skin))RTThemeManager.Apply(skin);
        if(Enum.TryParse<RTCalendarKind>(Option(args,"--calendar"),true,out var calendar))RTCalendar.Apply(calendar);
        if(all)
        {
            Directory.CreateDirectory(outputDir);
            foreach(var item in RTDesignCatalog.Components)Render(item,Path.Combine(outputDir,item.Name+".png"),width,height,rtl);
            return true;
        }
        var selected=RTDesignCatalog.Find(component!)??throw new ArgumentException("Unknown component: "+component);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);Render(selected,output,width,height,rtl);return true;
    }

    private static void Render(RTDesignComponent item,string path,int width,int height,bool rtl)
    {
        using var form=new RTForm{Text=item.Name,ClientSize=new Size(width,height),StartPosition=FormStartPosition.Manual,Location=new Point(-10000,-10000),ShowInTaskbar=false};
        var control=RTPreviewFactory.Create(item);control.Location=new Point(28,38);
        if(control.Width>width-56)control.Width=Math.Max(80,width-56);
        if(control.Height>height-76)control.Height=Math.Max(40,height-76);
        form.Controls.Add(control);
        form.Controls.Add(new Label{Text=item.Category+" / "+item.Name+" — "+item.Description,AutoSize=true,Location=new Point(28,12)});
        RTDesignPresets.ApplyRtl(form,rtl);
        form.Show();Application.DoEvents();form.PerformLayout();Application.DoEvents();
        using var bitmap=new Bitmap(form.ClientSize.Width,form.ClientSize.Height,PixelFormat.Format32bppPArgb);
        form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(path,ImageFormat.Png);form.Hide();
    }

    private static void RunInteractive(string[] args)
    {
        using var form=new RTForm{Text="RT WinForms Design Host",Width=1100,Height=720,StartPosition=FormStartPosition.CenterScreen};
        var search=new TextBox{Dock=DockStyle.Top,PlaceholderText="Search component..."};
        var split=new SplitContainer{Dock=DockStyle.Fill,SplitterDistance=380};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTDesignComponent.Name)};
        var preview=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(24)};
        var category=new ComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
        category.Items.Add("All");foreach(var c in RTDesignCatalog.Components.Select(x=>x.Category).Distinct().OrderBy(x=>x))category.Items.Add(c);category.SelectedIndex=0;
        split.Panel1.Controls.Add(list);split.Panel1.Controls.Add(category);split.Panel2.Controls.Add(preview);form.Controls.Add(split);form.Controls.Add(search);
        void RefreshList(){string text=search.Text.Trim(),cat=category.SelectedItem?.ToString()??"All";list.Items.Clear();list.Items.AddRange(RTDesignCatalog.Components.Where(x=>(cat=="All"||x.Category==cat)&&(text.Length==0||x.Name.Contains(text,StringComparison.OrdinalIgnoreCase)||x.Category.Contains(text,StringComparison.OrdinalIgnoreCase)||x.Description.Contains(text,StringComparison.OrdinalIgnoreCase))).Cast<object>().ToArray());}
        void ShowPreview()
        {
            while(preview.Controls.Count>0)preview.Controls[0].Dispose();if(list.SelectedItem is not RTDesignComponent item)return;
            try{var control=RTPreviewFactory.Create(item);control.Location=new Point(24,24);preview.Controls.Add(control);preview.Controls.Add(new Label{Text=item.Category+" / "+item.Name+" — "+item.Description,AutoSize=true,Location=new Point(24,control.Bottom+24)});}
            catch(Exception ex){preview.Controls.Add(new Label{Text=ex.Message,AutoSize=true,ForeColor=Color.Firebrick});}
        }
        search.TextChanged+=(_,_)=>RefreshList();category.SelectedIndexChanged+=(_,_)=>RefreshList();list.SelectedIndexChanged+=(_,_)=>ShowPreview();RefreshList();
        string? requested=args.FirstOrDefault(x=>!x.StartsWith("--",StringComparison.Ordinal));if(requested is not null){var item=RTDesignCatalog.Find(requested);if(item is not null){int i=list.Items.Cast<RTDesignComponent>().ToList().FindIndex(x=>x.Type==item.Type);if(i>=0)list.SelectedIndex=i;}}
        Application.Run(form);
    }

    private static string? Option(string[] args,string name){int i=Array.FindIndex(args,x=>x.Equals(name,StringComparison.OrdinalIgnoreCase));return i>=0&&i+1<args.Length?args[i+1]:null;}
    private static int ParseInt(string? text,int fallback,int min,int max)=>int.TryParse(text,out var value)?Math.Clamp(value,min,max):fallback;
}
