using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Navigation;

public sealed record RTNavigationPage(string Key,string Caption,Control Content,RTVectorIcon? Icon=null);

public class RTNavigationPane:UserControl
{
    private readonly RTFlowLayoutPanel menu=new(){Dock=DockStyle.Left,Width=210,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(8)};
    private readonly RTPanel host=new(){Dock=DockStyle.Fill};
    private readonly List<RTNavigationPage> pages=new();
    private readonly Dictionary<string,RTButton> buttons=new(StringComparer.Ordinal);
    private readonly Dictionary<string,Bitmap> iconBitmaps=new(StringComparer.Ordinal);
    private string? selectedKey;
    private int expandedMenuWidth=210;

    [DefaultValue(210)]public int MenuWidth{get=>menu.Width;set{expandedMenuWidth=Math.Max(120,value);if(!Collapsed)menu.Width=expandedMenuWidth;}}
    [DefaultValue(false)]public bool Collapsed{get=>menu.Width<80;set=>SetCollapsed(value);}
    [DefaultValue(56)]public int CollapsedWidth{get;set;}=56;
    [Browsable(false)]public string? SelectedKey=>selectedKey;
    public event EventHandler? SelectedPageChanged;

    public RTNavigationPane()
    {
        Controls.Add(host);Controls.Add(menu);RTThemeManager.Changed+=ThemeChanged;ApplyTheme();
    }

    public void AddPage(string key,string caption,Control content,RTVectorIcon? icon=null)
    {
        if(string.IsNullOrWhiteSpace(key))throw new ArgumentException("Page key is required.",nameof(key));
        ArgumentNullException.ThrowIfNull(content);
        if(pages.Any(p=>p.Key.Equals(key,StringComparison.Ordinal)))throw new ArgumentException("Duplicate page key.",nameof(key));
        content.Dock=DockStyle.Fill;content.Visible=false;host.Controls.Add(content);
        var page=new RTNavigationPage(key,caption,content,icon);pages.Add(page);
        var button=new RTButton{Text=caption,Width=Math.Max(80,menu.ClientSize.Width-24),Height=42,VisualStyle=RTButtonStyle.Flat,TextAlign=ContentAlignment.MiddleLeft,Tag=key,TextImageRelation=TextImageRelation.ImageBeforeText};
        if(icon is not null){var bitmap=icon.Render(20,RTThemeManager.Current.Text);iconBitmaps[key]=bitmap;button.Image=bitmap;}
        button.Click+=(_,_)=>SelectPage(key);buttons.Add(key,button);menu.Controls.Add(button);
        if(selectedKey is null)SelectPage(key);
    }

    public bool SelectPage(string key)
    {
        var page=pages.FirstOrDefault(p=>p.Key.Equals(key,StringComparison.Ordinal));if(page is null)return false;
        foreach(var p in pages)p.Content.Visible=false;page.Content.Visible=true;page.Content.BringToFront();selectedKey=page.Key;
        foreach(var pair in buttons)pair.Value.VisualStyle=pair.Key==selectedKey?RTButtonStyle.Primary:RTButtonStyle.Flat;
        SelectedPageChanged?.Invoke(this,EventArgs.Empty);return true;
    }

    public void RemovePage(string key,bool disposeContent=true)
    {
        int index=pages.FindIndex(p=>p.Key.Equals(key,StringComparison.Ordinal));if(index<0)return;var page=pages[index];pages.RemoveAt(index);
        if(buttons.Remove(key,out var button))button.Dispose();
        if(iconBitmaps.Remove(key,out var bitmap))bitmap.Dispose();
        host.Controls.Remove(page.Content);if(disposeContent)page.Content.Dispose();
        if(selectedKey==key){selectedKey=null;if(pages.Count>0)SelectPage(pages[Math.Min(index,pages.Count-1)].Key);}
    }

    public void SetCollapsed(bool value)
    {
        if(value&&!Collapsed)expandedMenuWidth=Math.Max(120,menu.Width);
        int target=value?Math.Max(42,CollapsedWidth):expandedMenuWidth;
        menu.Width=target;
        foreach(var p in pages)
        {
            if(!buttons.TryGetValue(p.Key,out var button))continue;
            button.Width=Math.Max(40,menu.ClientSize.Width-24);button.Text=value?Initials(p.Caption):p.Caption;button.TextAlign=value?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft;
        }
    }

    private static string Initials(string caption)
    {
        var words=(caption??"").Split(' ',StringSplitOptions.RemoveEmptyEntries);if(words.Length==0)return "•";
        return string.Concat(words.Take(2).Select(w=>char.ToUpper(w[0],System.Globalization.CultureInfo.CurrentCulture)));
    }

    private void ThemeChanged(object? s,EventArgs e){RefreshIcons();ApplyTheme();}
    private void RefreshIcons()
    {
        foreach(var page in pages)
        {
            if(page.Icon is null||!buttons.TryGetValue(page.Key,out var button))continue;
            var next=page.Icon.Render(20,RTThemeManager.Current.Text);
            if(iconBitmaps.Remove(page.Key,out var old))old.Dispose();iconBitmaps[page.Key]=next;button.Image=next;
        }
    }
    private void ApplyTheme(){var t=RTThemeManager.Current;BackColor=host.BackColor=menu.BackColor=t.Surface;ForeColor=t.Text;Invalidate(true);}
    protected override void Dispose(bool disposing){if(disposing){RTThemeManager.Changed-=ThemeChanged;foreach(var image in iconBitmaps.Values)image.Dispose();iconBitmaps.Clear();}base.Dispose(disposing);}
}
