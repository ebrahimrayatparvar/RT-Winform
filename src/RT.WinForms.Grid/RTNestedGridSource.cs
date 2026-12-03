using System.Globalization;
using RT.WinForms.Core;

namespace RT.WinForms.Grid;

public sealed record RTGroupSummary(string Column, RTSummaryKind Kind);

public enum RTGroupInterval
{
    Value,
    Date,
    Year,
    YearMonth,
    FirstLetter,
    NumericRange
}

public sealed record RTGroupDescriptor(
    string Column,
    RTGroupInterval Interval = RTGroupInterval.Value,
    decimal NumericRangeSize = 100m,
    string? Caption = null);

public sealed record RTNumericGroupKey(decimal Start, decimal End)
{
    public override string ToString() => $"{Start:G} – {End:G}";
}

/// <summary>
/// Expandable multi-level grouping with typed source rows, intervals, stable group paths
/// and cached aggregate summaries.
/// </summary>
public sealed class RTNestedGridSource : IRTGridSource
{
    private sealed class Node
    {
        public required int Id;
        public required int Level;
        public object? Key;
        public required int[] Rows;
        public List<Node> Children = new();
    }

    private readonly record struct SummaryCacheKey(int GroupId, string Column, RTSummaryKind Kind);

    private readonly IRTGridSource source;
    private readonly RTGroupDescriptor[] groups;
    private readonly string labelColumn;
    private readonly RTGroupSummary[] summaries;
    private readonly List<Node> roots;
    private readonly HashSet<int> collapsed = new();
    private readonly List<(Node? Group, int Row)> visible = new();
    private readonly Dictionary<SummaryCacheKey, object?> summaryCache = new();
    private int nextId;

    public RTNestedGridSource(
        IRTGridSource source,
        IEnumerable<string> groupColumns,
        string labelColumn,
        IEnumerable<RTGroupSummary>? summaries = null)
        : this(
            source,
            groupColumns.Select(x => new RTGroupDescriptor(x)),
            labelColumn,
            summaries)
    {
    }

    public RTNestedGridSource(
        IRTGridSource source,
        IEnumerable<RTGroupDescriptor> descriptors,
        string labelColumn,
        IEnumerable<RTGroupSummary>? summaries = null)
    {
        this.source = source ?? throw new ArgumentNullException(nameof(source));
        groups = descriptors?.ToArray() ?? throw new ArgumentNullException(nameof(descriptors));
        this.labelColumn = string.IsNullOrWhiteSpace(labelColumn)
            ? throw new ArgumentException("Label column is required.", nameof(labelColumn))
            : labelColumn;
        this.summaries = summaries?.ToArray() ?? Array.Empty<RTGroupSummary>();

        if (groups.Length is < 1 or > 16 ||
            groups.Any(x => string.IsNullOrWhiteSpace(x.Column)) ||
            groups.Select(x => x.Column).Distinct(StringComparer.Ordinal).Count() != groups.Length)
        {
            throw new ArgumentException("Supply 1–16 distinct grouping columns.", nameof(descriptors));
        }

        if (groups.Any(x => x.Interval == RTGroupInterval.NumericRange && x.NumericRangeSize <= 0))
        {
            throw new ArgumentException("Numeric range size must be positive.", nameof(descriptors));
        }

        if (this.summaries.Any(x => string.IsNullOrWhiteSpace(x.Column)))
        {
            throw new ArgumentException("Summary columns cannot be empty.", nameof(summaries));
        }

        roots = Build(Enumerable.Range(0, source.RowCount).ToArray(), 0);
        Rebuild();
    }

    public int RowCount => visible.Count;

    public IReadOnlyList<RTGroupDescriptor> Descriptors => groups;

    public int CachedSummaryCount => summaryCache.Count;

    public bool IsGroupRow(int row)
    {
        ValidateVisibleRow(row);
        return visible[row].Group is not null;
    }

    public int? GetSourceRow(int row)
    {
        ValidateVisibleRow(row);
        return visible[row].Group is null ? visible[row].Row : null;
    }

    public void Toggle(int row)
    {
        ValidateVisibleRow(row);

        var node = visible[row].Group;
        if (node is null)
        {
            return;
        }

        if (!collapsed.Add(node.Id))
        {
            collapsed.Remove(node.Id);
        }

        Rebuild();
    }

    public void ExpandAll()
    {
        collapsed.Clear();
        Rebuild();
    }

    public void CollapseAll()
    {
        foreach (var node in AllNodes(roots))
        {
            collapsed.Add(node.Id);
        }

        Rebuild();
    }

    /// <summary>
    /// Clears cached group summaries. Call this after the underlying source values change
    /// when the grouping structure itself is still valid.
    /// </summary>
    public void InvalidateSummaries()
    {
        summaryCache.Clear();
    }

    public object? GetValue(int row, string column)
    {
        ValidateVisibleRow(row);
        ArgumentException.ThrowIfNullOrWhiteSpace(column);

        var entry = visible[row];

        if (entry.Group is not { } node)
        {
            return source.GetValue(entry.Row, column);
        }

        var descriptor = groups[node.Level];

        if (column == labelColumn)
        {
            return new string(' ', node.Level * 3) +
                   (collapsed.Contains(node.Id) ? "▸ " : "▾ ") +
                   (descriptor.Caption ?? descriptor.Column) +
                   ": " +
                   Display(node.Key) +
                   " (" +
                   node.Rows.Length +
                   ")";
        }

        var summary = summaries.FirstOrDefault(x => string.Equals(x.Column, column, StringComparison.Ordinal));
        if (summary is null)
        {
            return null;
        }

        var cacheKey = new SummaryCacheKey(node.Id, summary.Column, summary.Kind);
        if (summaryCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var value = CalculateSummary(node, summary);
        summaryCache[cacheKey] = value;
        return value;
    }

    private object? CalculateSummary(Node node, RTGroupSummary summary)
    {
        if (summary.Kind == RTSummaryKind.Count)
        {
            return node.Rows.Length;
        }

        var values = node.Rows
            .Select(row => source.GetValue(row, summary.Column))
            .Where(value => value is not null && value != DBNull.Value)
            .ToArray();

        object? result = summary.Kind switch
        {
            RTSummaryKind.Sum => values.Sum(value => Convert.ToDecimal(value, CultureInfo.InvariantCulture)),
            RTSummaryKind.Average => Average(values),
            RTSummaryKind.Minimum => Extreme(values, minimum: true),
            RTSummaryKind.Maximum => Extreme(values, minimum: false),
            _ => null
        };

        return result;
    }

    private static object? Average(IReadOnlyList<object?> values)
    {
        if (values.Count == 0)
        {
            return null;
        }

        decimal sum = 0;
        foreach (var value in values)
        {
            sum += Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        return sum / values.Count;
    }

    private static object? Extreme(IReadOnlyList<object?> values, bool minimum)
    {
        object? result = null;

        foreach (var value in values)
        {
            if (value is null)
            {
                continue;
            }

            if (result is null)
            {
                result = value;
                continue;
            }

            int compare = RTGridQuery.CompareValue(value, result);
            if ((minimum && compare < 0) || (!minimum && compare > 0))
            {
                result = value;
            }
        }

        return result;
    }

    private List<Node> Build(int[] rows, int level)
    {
        var descriptor = groups[level];
        var result = new List<Node>();

        foreach (var group in rows.GroupBy(row => GroupKey(source.GetValue(row, descriptor.Column), descriptor)))
        {
            var node = new Node
            {
                Id = nextId++,
                Level = level,
                Key = group.Key,
                Rows = group.ToArray()
            };

            if (level + 1 < groups.Length)
            {
                node.Children = Build(node.Rows, level + 1);
            }

            result.Add(node);
        }

        return result;
    }

    private static object? GroupKey(object? value, RTGroupDescriptor descriptor)
    {
        if (value is null || value == DBNull.Value)
        {
            return null;
        }

        return descriptor.Interval switch
        {
            RTGroupInterval.Value => value,
            RTGroupInterval.FirstLetter => FirstLetter(value),
            RTGroupInterval.Date => DateKey(value),
            RTGroupInterval.Year => YearKey(value),
            RTGroupInterval.YearMonth => YearMonthKey(value),
            RTGroupInterval.NumericRange => RangeKey(value, descriptor.NumericRangeSize),
            _ => value
        };
    }

    private static object FirstLetter(object value)
    {
        string text = Convert.ToString(value, CultureInfo.CurrentCulture)?.Trim() ?? string.Empty;
        return text.Length == 0 ? "(empty)" : text[..1].ToUpper(CultureInfo.CurrentCulture);
    }

    private static DateOnly DateKey(object value) => value switch
    {
        DateTime dateTime => DateOnly.FromDateTime(dateTime),
        DateOnly dateOnly => dateOnly,
        _ => throw new ArgumentException("Date grouping requires DateTime or DateOnly values.")
    };

    private static int YearKey(object value)
    {
        DateTime date = value switch
        {
            DateTime dateTime => dateTime,
            DateOnly dateOnly => dateOnly.ToDateTime(TimeOnly.MinValue),
            _ => throw new ArgumentException("Year grouping requires DateTime or DateOnly values.")
        };

        return RTCalendar.DisplayCalendar == RTCalendarKind.Persian
            ? new PersianCalendar().GetYear(date)
            : date.Year;
    }

    private static string YearMonthKey(object value)
    {
        DateTime date = value switch
        {
            DateTime dateTime => dateTime,
            DateOnly dateOnly => dateOnly.ToDateTime(TimeOnly.MinValue),
            _ => throw new ArgumentException("Year/month grouping requires DateTime or DateOnly values.")
        };

        if (RTCalendar.DisplayCalendar == RTCalendarKind.Persian)
        {
            var persian = new PersianCalendar();
            return $"{persian.GetYear(date):0000}/{persian.GetMonth(date):00}";
        }

        return $"{date.Year:0000}/{date.Month:00}";
    }

    private static RTNumericGroupKey RangeKey(object value, decimal size)
    {
        decimal number = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        decimal start = Math.Floor(number / size) * size;
        return new RTNumericGroupKey(start, start + size);
    }

    private void Rebuild()
    {
        visible.Clear();

        foreach (var node in roots)
        {
            Append(node);
        }
    }

    private void Append(Node node)
    {
        visible.Add((node, -1));

        if (collapsed.Contains(node.Id))
        {
            return;
        }

        if (node.Children.Count > 0)
        {
            foreach (var child in node.Children)
            {
                Append(child);
            }

            return;
        }

        foreach (int row in node.Rows)
        {
            visible.Add((null, row));
        }
    }

    private static IEnumerable<Node> AllNodes(IEnumerable<Node> nodes)
    {
        foreach (var node in nodes)
        {
            yield return node;

            foreach (var child in AllNodes(node.Children))
            {
                yield return child;
            }
        }
    }

    private static string Display(object? value) => value switch
    {
        DateTime dateTime => RTCalendar.Format(dateTime),
        DateOnly dateOnly => RTCalendar.Format(dateOnly.ToDateTime(TimeOnly.MinValue)),
        null => "(empty)",
        _ => Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty
    };

    private void ValidateVisibleRow(int row)
    {
        if ((uint)row >= (uint)visible.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(row));
        }
    }
}
