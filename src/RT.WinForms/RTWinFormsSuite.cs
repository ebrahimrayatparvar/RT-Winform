namespace RT.WinForms;

/// <summary>
/// Entry point metadata for the unified RT WinForms distribution.
/// Referencing the RT.WinForms project or NuGet package brings in the complete component suite.
/// </summary>
public static class RTWinFormsSuite
{
    public const string ProductName = "RT WinForms";
    public const string UnifiedPackageId = "RT.WinForms";

    public static IReadOnlyList<string> Modules { get; } = new[]
    {
        "Core",
        "Controls",
        "Grid",
        "TreeList",
        "Pivot",
        "Export",
        "Charts",
        "Navigation",
        "Printing",
        "Scheduler",
        "Spreadsheet",
        "Design"
    };
}
