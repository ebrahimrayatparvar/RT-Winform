using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Navigation;

public sealed class RTDocumentClosingEventArgs : CancelEventArgs
{
    public string Key { get; }
    public Control Content { get; }

    public RTDocumentClosingEventArgs(string key, Control content)
    {
        Key = key;
        Content = content;
    }
}

public class RTDocumentManager : UserControl
{
    private sealed record Entry(string Key, TabPage Page, Control Content);

    private readonly RTTabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly Dictionary<string, Entry> entries = new(StringComparer.OrdinalIgnoreCase);

    [DefaultValue(true)]
    public bool ShowCloseButtons { get; set; } = true;

    [DefaultValue(false)]
    public bool DisposeContentOnClose { get; set; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? ActiveKey => tabs.SelectedTab?.Tag as string;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? ActiveContent =>
        ActiveKey is string key && entries.TryGetValue(key, out var entry)
            ? entry.Content
            : null;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyCollection<string> Keys => entries.Keys.ToArray();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int DocumentCount => entries.Count;

    public event EventHandler<RTDocumentClosingEventArgs>? DocumentClosing;
    public event EventHandler? ActiveDocumentChanged;

    public RTDocumentManager()
    {
        Controls.Add(tabs);
        tabs.SelectedIndexChanged += (_, _) => ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
        tabs.MouseDown += TabsMouseDown;
    }

    public Control Open(string key, string title, Func<Control> factory, bool select = true)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Document key is required.", nameof(key));
        }

        ArgumentNullException.ThrowIfNull(factory);

        if (entries.TryGetValue(key, out var existing))
        {
            if (select)
            {
                tabs.SelectedTab = existing.Page;
            }

            return existing.Content;
        }

        var content = factory() ?? throw new InvalidOperationException("Document factory returned null.");
        content.Dock = DockStyle.Fill;

        var page = new TabPage(title) { Tag = key };
        page.Controls.Add(content);

        entries.Add(key, new Entry(key, page, content));
        tabs.TabPages.Add(page);

        if (select)
        {
            tabs.SelectedTab = page;
        }

        return content;
    }

    public bool Contains(string key) => entries.ContainsKey(key);

    public bool TryGetContent(string key, out Control? content)
    {
        if (entries.TryGetValue(key, out var entry))
        {
            content = entry.Content;
            return true;
        }

        content = null;
        return false;
    }

    public bool Activate(string key)
    {
        if (!entries.TryGetValue(key, out var entry))
        {
            return false;
        }

        tabs.SelectedTab = entry.Page;
        return true;
    }

    public bool Rename(string key, string title)
    {
        if (!entries.TryGetValue(key, out var entry))
        {
            return false;
        }

        entry.Page.Text = title ?? string.Empty;
        return true;
    }

    public bool Close(string key)
    {
        if (!entries.TryGetValue(key, out var entry))
        {
            return false;
        }

        var args = new RTDocumentClosingEventArgs(key, entry.Content);
        DocumentClosing?.Invoke(this, args);

        if (args.Cancel)
        {
            return false;
        }

        entries.Remove(key);
        tabs.TabPages.Remove(entry.Page);

        if (DisposeContentOnClose)
        {
            entry.Content.Dispose();
        }
        else
        {
            entry.Content.Parent = null;
        }

        entry.Page.Dispose();
        return true;
    }

    public bool CloseActive()
    {
        return ActiveKey is string key && Close(key);
    }

    public int CloseAll()
    {
        int closed = 0;

        foreach (var key in entries.Keys.ToArray())
        {
            if (!Close(key))
            {
                break;
            }

            closed++;
        }

        return closed;
    }

    public int CloseOthers(string key)
    {
        if (!entries.ContainsKey(key))
        {
            return 0;
        }

        int closed = 0;

        foreach (var other in entries.Keys.Where(x => !x.Equals(key, StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            if (!Close(other))
            {
                continue;
            }

            closed++;
        }

        Activate(key);
        return closed;
    }

    public int CloseToRight(string key)
    {
        if (!entries.TryGetValue(key, out var anchor))
        {
            return 0;
        }

        int anchorIndex = tabs.TabPages.IndexOf(anchor.Page);
        if (anchorIndex < 0)
        {
            return 0;
        }

        var keys = tabs.TabPages
            .Cast<TabPage>()
            .Skip(anchorIndex + 1)
            .Select(page => page.Tag as string)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Cast<string>()
            .ToArray();

        int closed = 0;

        foreach (var item in keys)
        {
            if (Close(item))
            {
                closed++;
            }
        }

        Activate(key);
        return closed;
    }

    public bool SelectNext()
    {
        if (tabs.TabCount < 2)
        {
            return false;
        }

        tabs.SelectedIndex = (tabs.SelectedIndex + 1) % tabs.TabCount;
        return true;
    }

    public bool SelectPrevious()
    {
        if (tabs.TabCount < 2)
        {
            return false;
        }

        tabs.SelectedIndex = (tabs.SelectedIndex - 1 + tabs.TabCount) % tabs.TabCount;
        return true;
    }

    private void TabsMouseDown(object? sender, MouseEventArgs e)
    {
        if (!ShowCloseButtons || e.Button != MouseButtons.Middle)
        {
            return;
        }

        for (int i = 0; i < tabs.TabPages.Count; i++)
        {
            if (tabs.GetTabRect(i).Contains(e.Location) &&
                tabs.TabPages[i].Tag is string key)
            {
                Close(key);
                break;
            }
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, System.Windows.Forms.Keys keyData)
    {
        if (keyData == (System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.W) ||
            keyData == (System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.F4))
        {
            if (CloseActive())
            {
                return true;
            }
        }

        if (keyData == (System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Tab))
        {
            return SelectNext() || base.ProcessCmdKey(ref msg, keyData);
        }

        if (keyData == (System.Windows.Forms.Keys.Control | System.Windows.Forms.Keys.Shift | System.Windows.Forms.Keys.Tab))
        {
            return SelectPrevious() || base.ProcessCmdKey(ref msg, keyData);
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }
}
