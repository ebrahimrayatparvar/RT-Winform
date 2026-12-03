namespace RT.WinForms.Spreadsheet;

public sealed record RTSpreadsheetColumnView(int Index,int Width,bool Visible);

public sealed record RTSpreadsheetViewState(
    int FrozenRows,
    int FrozenColumns,
    RTSpreadsheetColumnView[] Columns,
    int[] HiddenRows,
    string? FilterRange,
    RTSpreadsheetFilter[] Filters,
    bool FilterHasHeader=true);
