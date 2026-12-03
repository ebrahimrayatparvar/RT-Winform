using System.ComponentModel;
using RT.WinForms.Controls;
using RT.WinForms.Core;

namespace RT.WinForms.Grid;

[DefaultEvent(nameof(SearchChanged))]
public class RTGridSearchPanel : UserControl
{
    private readonly RTRoundedTextEdit search = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Find..."
    };

    private readonly RTButton next = new()
    {
        Dock = DockStyle.Right,
        Width = 60,
        Text = "Next",
        VisualStyle = RTButtonStyle.Outline
    };

    private readonly RTButton previous = new()
    {
        Dock = DockStyle.Right,
        Width = 70,
        Text = "Previous",
        VisualStyle = RTButtonStyle.Outline
    };

    private readonly RTButton clear = new()
    {
        Dock = DockStyle.Right,
        Width = 38,
        Text = "×",
        VisualStyle = RTButtonStyle.Flat
    };

    private readonly RTLabel status = new()
    {
        Dock = DockStyle.Right,
        Width = 90,
        TextAlign = ContentAlignment.MiddleCenter
    };

    private RTGridControl? grid;
    private readonly List<(int Row, int Col)> matches = new();
    private int current = -1;
    private bool searchAllColumns = true;
    private bool matchCase;
    private bool wholeWord;
    private bool wrapSearch = true;

    [DefaultValue(true)]
    public bool SearchAllColumns
    {
        get => searchAllColumns;
        set
        {
            if (searchAllColumns == value) return;
            searchAllColumns = value;
            Rebuild();
        }
    }

    [DefaultValue(false)]
    public bool MatchCase
    {
        get => matchCase;
        set
        {
            if (matchCase == value) return;
            matchCase = value;
            Rebuild();
        }
    }

    [DefaultValue(false)]
    public bool WholeWord
    {
        get => wholeWord;
        set
        {
            if (wholeWord == value) return;
            wholeWord = value;
            Rebuild();
        }
    }

    [DefaultValue(true)]
    public bool WrapSearch
    {
        get => wrapSearch;
        set => wrapSearch = value;
    }

    [DefaultValue("")]
    public string Query
    {
        get => search.Text;
        set => search.Text = value ?? string.Empty;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int MatchCount => matches.Count;

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CurrentMatchIndex => current;

    public event EventHandler? SearchChanged;
    public event EventHandler? CurrentMatchChanged;

    public RTGridSearchPanel()
    {
        Height = 38;
        Controls.Add(search);
        Controls.Add(clear);
        Controls.Add(status);
        Controls.Add(next);
        Controls.Add(previous);

        search.TextChanged += SearchTextChanged;
        search.KeyDown += SearchKeyDown;
        next.Click += (_, _) => Move(1);
        previous.Click += (_, _) => Move(-1);
        clear.Click += (_, _) => ClearSearch();

        RTLocalization.Changed += LocalizationChanged;
        ApplyLocalization();
        UpdateStatus();
    }

    public void Attach(RTGridControl value)
    {
        grid = value ?? throw new ArgumentNullException(nameof(value));
        Rebuild();
    }

    public void Detach()
    {
        grid = null;
        matches.Clear();
        current = -1;
        UpdateStatus();
    }

    public void ClearSearch()
    {
        if (search.Text.Length == 0)
        {
            matches.Clear();
            current = -1;
            UpdateStatus();
            return;
        }

        search.Clear();
    }

    public bool FindNext() => Move(1);

    public bool FindPrevious() => Move(-1);

    private void SearchTextChanged(object? sender, EventArgs e)
    {
        Rebuild();
        SearchChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Enter)
        {
            e.SuppressKeyPress = true;
            if (e.Shift)
            {
                Move(-1);
            }
            else
            {
                Move(1);
            }

            return;
        }

        if (e.KeyCode == Keys.Escape)
        {
            e.SuppressKeyPress = true;
            ClearSearch();
        }
    }

    private void Rebuild()
    {
        matches.Clear();
        current = -1;

        if (grid?.Source is null || string.IsNullOrWhiteSpace(search.Text))
        {
            UpdateStatus();
            return;
        }

        string term = search.Text.Trim();
        var comparison = MatchCase
            ? StringComparison.CurrentCulture
            : StringComparison.CurrentCultureIgnoreCase;

        var columns = grid.Columns
            .Cast<DataGridViewColumn>()
            .Where(column =>
                column.Visible &&
                (SearchAllColumns ||
                 grid.CurrentCell is not null &&
                 column.Index == grid.CurrentCell.ColumnIndex))
            .OrderBy(column => column.DisplayIndex)
            .ToArray();

        for (int row = 0; row < grid.Source.RowCount; row++)
        {
            foreach (var column in columns)
            {
                string text = Convert.ToString(grid.Source.GetValue(row, column.Name)) ?? string.Empty;

                if (IsMatch(text, term, comparison))
                {
                    matches.Add((row, column.Index));
                }
            }
        }

        if (matches.Count > 0)
        {
            current = 0;
            SelectCurrent();
        }

        UpdateStatus();
    }

    private bool IsMatch(string text, string term, StringComparison comparison)
    {
        if (!WholeWord)
        {
            return text.Contains(term, comparison);
        }

        int start = 0;
        while (start <= text.Length - term.Length)
        {
            int index = text.IndexOf(term, start, comparison);
            if (index < 0)
            {
                return false;
            }

            bool leftBoundary = index == 0 || !IsWordCharacter(text[index - 1]);
            int end = index + term.Length;
            bool rightBoundary = end == text.Length || !IsWordCharacter(text[end]);

            if (leftBoundary && rightBoundary)
            {
                return true;
            }

            start = index + Math.Max(1, term.Length);
        }

        return false;
    }

    private static bool IsWordCharacter(char value) =>
        char.IsLetterOrDigit(value) || value == '_';

    private bool Move(int delta)
    {
        if (matches.Count == 0)
        {
            return false;
        }

        int nextIndex = current < 0 ? 0 : current + delta;

        if (WrapSearch)
        {
            nextIndex = (nextIndex % matches.Count + matches.Count) % matches.Count;
        }
        else
        {
            nextIndex = Math.Clamp(nextIndex, 0, matches.Count - 1);
            if (nextIndex == current)
            {
                return false;
            }
        }

        current = nextIndex;
        SelectCurrent();
        UpdateStatus();
        CurrentMatchChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void SelectCurrent()
    {
        if (grid is null || current < 0 || current >= matches.Count)
        {
            return;
        }

        var match = matches[current];

        if (match.Row < 0 ||
            match.Row >= grid.RowCount ||
            match.Col < 0 ||
            match.Col >= grid.ColumnCount)
        {
            return;
        }

        grid.CurrentCell = grid.Rows[match.Row].Cells[match.Col];

        if (match.Row >= 0)
        {
            grid.FirstDisplayedScrollingRowIndex = match.Row;
        }
    }

    private void UpdateStatus()
    {
        status.Text = matches.Count == 0
            ? "0 / 0"
            : $"{current + 1} / {matches.Count}";

        previous.Enabled = matches.Count > 0;
        next.Enabled = matches.Count > 0;
        clear.Enabled = search.Text.Length > 0;
    }

    private void LocalizationChanged(object? sender, EventArgs e) => ApplyLocalization();

    private void ApplyLocalization()
    {
        search.PlaceholderText = RTLocalization.Text("Common.Search", "Find...");
        next.Text = RTLocalization.Text("Common.Next", "Next");
        previous.Text = RTLocalization.Text("Common.Previous", "Previous");
        AccessibleName = RTLocalization.Text("Grid.SearchPanel", "Grid search");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            RTLocalization.Changed -= LocalizationChanged;
            search.TextChanged -= SearchTextChanged;
            search.KeyDown -= SearchKeyDown;
        }

        base.Dispose(disposing);
    }
}
