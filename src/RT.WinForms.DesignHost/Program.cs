using System.Drawing.Imaging;
using RT.WinForms.Core;
using RT.WinForms.Controls;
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
        form.Controls.Add(new RTLabel{Text=item.Category+" / "+item.Name+" — "+item.Description,AutoSize=true,Location=new Point(28,12),Tone=RTLabelTone.Muted});
        RTDesignPresets.ApplyRtl(form,rtl);
        form.Show();Application.DoEvents();form.PerformLayout();Application.DoEvents();
        using var bitmap=new Bitmap(form.ClientSize.Width,form.ClientSize.Height,PixelFormat.Format32bppPArgb);
        form.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(path,ImageFormat.Png);form.Hide();
    }

    private static void RunInteractive(string[] args)
    {
        using var form=new RTForm{Text="RT WinForms Design Host",Width=1320,Height=820,StartPosition=FormStartPosition.CenterScreen};
        var top=new RTFlowLayoutPanel{Dock=DockStyle.Top,Height=48,WrapContents=false,Padding=new Padding(5),AlternateSurface=true};
        var search=new RTTextBox{Width=260,PlaceholderText="Search component..."};
        var skin=new RTComboBox{Width=140,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTSkin>()};
        var density=new RTComboBox{Width=120,DropDownStyle=ComboBoxStyle.DropDownList,DataSource=Enum.GetValues<RTDensity>()};
        var rtl=new RTCheckBox{Text="RTL",AutoSize=true,Margin=new Padding(10,8,6,0)};
        var copyCode=new RTButton{Text="Copy C#",AutoSize=true,VisualStyle=RTButtonStyle.Outline};
        top.Controls.AddRange(new Control[]{search,skin,density,rtl,copyCode});

        var outer=new RTSplitContainer{Dock=DockStyle.Fill,SplitterDistance=340,ShowGrip=true};
        var list=new RTListBox{Dock=DockStyle.Fill,DisplayMember=nameof(RTDesignComponent.Name)};
        var category=new RTComboBox{Dock=DockStyle.Top,DropDownStyle=ComboBoxStyle.DropDownList};
        category.Items.Add("All");foreach(var c in RTDesignCatalog.Components.Select(x=>x.Category).Distinct().OrderBy(x=>x))category.Items.Add(c);category.SelectedIndex=0;
        outer.Panel1.Controls.Add(list);outer.Panel1.Controls.Add(category);

        var right=new RTSplitContainer{Dock=DockStyle.Fill,SplitterDistance=650,ShowGrip=true};
        var preview=new RTScrollPanel{Dock=DockStyle.Fill,Padding=new Padding(24)};
        var inspector=new RTPropertyGrid{Dock=DockStyle.Fill,ToolbarVisible=true,HelpVisible=true,PropertySort=PropertySort.Categorized};
        right.Panel1.Controls.Add(preview);right.Panel2.Controls.Add(inspector);outer.Panel2.Controls.Add(right);
        form.Controls.Add(outer);form.Controls.Add(top);
        Control? active=null;

        void ApplyHostTheme()
        {
            if(skin.SelectedItem is RTSkin selected&&density.SelectedItem is RTDensity d)RTThemeManager.Apply(selected,d);
            RTDesignPresets.ApplyRtl(form,rtl.Checked);
            var t=RTThemeManager.Current;preview.BackColor=t.Surface;list.BackColor=t.Surface;list.ForeColor=t.Text;
        }
        void RefreshList()
        {
            string text=search.Text.Trim(),cat=category.SelectedItem?.ToString()??"All";list.Items.Clear();
            list.Items.AddRange(RTDesignCatalog.Components.Where(x=>(cat=="All"||x.Category==cat)&&(text.Length==0||x.Name.Contains(text,StringComparison.OrdinalIgnoreCase)||x.Category.Contains(text,StringComparison.OrdinalIgnoreCase)||x.Description.Contains(text,StringComparison.OrdinalIgnoreCase))).Cast<object>().ToArray());
        }
        void ShowPreview()
        {
            inspector.SelectedObject=null;active=null;while(preview.Controls.Count>0)preview.Controls[0].Dispose();if(list.SelectedItem is not RTDesignComponent item)return;
            try
            {
                active=RTPreviewFactory.Create(item);active.Location=new Point(24,38);preview.Controls.Add(active);
                preview.Controls.Add(new RTLabel{Text=item.Category+" / "+item.Name+" — "+item.Description,AutoSize=true,Location=new Point(24,12),Tone=RTLabelTone.Muted});
                inspector.SelectedObject=active;RTDesignPresets.ApplyRtl(active,rtl.Checked);
            }
            catch(Exception ex){preview.Controls.Add(new RTLabel{Text=ex.Message,AutoSize=true,Tone=RTLabelTone.Danger});}
        }
        search.TextChanged+=(_,_)=>RefreshList();category.SelectedIndexChanged+=(_,_)=>RefreshList();list.SelectedIndexChanged+=(_,_)=>ShowPreview();
        skin.SelectedIndexChanged+=(_,_)=>ApplyHostTheme();density.SelectedIndexChanged+=(_,_)=>ApplyHostTheme();rtl.CheckedChanged+=(_,_)=>ApplyHostTheme();
        inspector.PropertyValueChanged+=(_,_)=>{active?.Invalidate(true);preview.PerformLayout();};
        copyCode.Click+=(_,_)=>{if(active is null)return;string name=Char.ToLowerInvariant(active.GetType().Name[0])+active.GetType().Name[1..];Clipboard.SetText(RTDesignCodeGenerator.GenerateInitializer(active,name));};
        skin.SelectedItem=RTSkin.ModernLight;density.SelectedItem=RTDensity.Comfortable;RefreshList();ApplyHostTheme();
        string? requested=args.FirstOrDefault(x=>!x.StartsWith("--",StringComparison.Ordinal));if(requested is not null){var item=RTDesignCatalog.Find(requested);if(item is not null){int i=list.Items.Cast<RTDesignComponent>().ToList().FindIndex(x=>x.Type==item.Type);if(i>=0)list.SelectedIndex=i;}}
        Application.Run(form);
    }

    private static string? Option(string[] args,string name){int i=Array.FindIndex(args,x=>x.Equals(name,StringComparison.OrdinalIgnoreCase));return i>=0&&i+1<args.Length?args[i+1]:null;}
    private static int ParseInt(string? text,int fallback,int min,int max)=>int.TryParse(text,out var value)?Math.Clamp(value,min,max):fallback;
}
