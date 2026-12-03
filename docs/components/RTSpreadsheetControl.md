# RTSpreadsheetControl and RTWorkbookControl

![Concept illustration](../images/RTSpreadsheetControl.svg)

Lightweight spreadsheet module with no Office/Excel runtime dependency.

## Spreadsheet

`RTSpreadsheetControl` provides:

- virtual editable cells with A/B/C column names and numbered rows
- formula bar and cell address box
- typed number, boolean and Gregorian `DateTime` values
- Gregorian/Persian date display through `RTCalendar`
- formulas with cell references and ranges
- arithmetic, power and comparisons
- `SUM`, `AVERAGE`, `MIN`, `MAX`, `COUNT`, `ROUND`, `ABS`, `IF`
- circular-reference and divide-by-zero display errors
- Ctrl+C / Ctrl+V TSV clipboard
- Ctrl+D fill down and Ctrl+R fill right with relative-reference translation
- grouped undo/redo with Ctrl+Z / Ctrl+Y
- find/replace through `RTSpreadsheetFindPanel`, including optional formula search

```csharp
var sheet = new RTSpreadsheetControl();
sheet.SetCell(0, 0, "Qty");
sheet.SetCell(0, 1, "Price");
sheet.SetCell(0, 2, "Total");
sheet.SetCell(1, 0, 3m);
sheet.SetCell(1, 1, 12.50m);
sheet.SetCell(1, 2, "=A2*B2");
sheet.SetCell(2, 2, "=IF(C2>30,\"High\",\"Normal\")");
```

Formula syntax uses invariant decimal `.` and comma argument separators.

## Workbook

`RTWorkbookControl` provides multiple closable/reorderable sheets, Add/Rename/Remove/Select APIs, typed JSON persistence and CSV import/export for the active sheet.

```csharp
var book = new RTWorkbookControl();
book.AddSheet("Summary");
book.SaveJson("report.rtwb.json");
book.LoadJson("report.rtwb.json");
```

Formulas support sheet-local and cross-sheet references. Use `Sheet1!A1` for simple sheet names or `'Sales 1405'!B2:C10` for names that require quoting. Renaming a sheet rewrites dependent formulas; deleting a referenced sheet converts those references to `#REF!`.


## Find/replace

```csharp
var finder = new RTSpreadsheetFindPanel { Dock = DockStyle.Top };
finder.Attach(sheet);
```

Paste, Fill Down, Fill Right and multi-cell Delete are recorded as grouped history operations, so one Undo reverses the complete action.


## Cell styling

`RTSpreadsheetCellStyle` supports foreground/background ARGB, bold, italic, underline, alignment, wrap and numeric format strings. Style changes participate in Undo/Redo and are stored in workbook JSON.

```csharp
sheet.ApplyStyleToSelection(new RTSpreadsheetCellStyle(
    BackColorArgb: Color.Lavender.ToArgb(),
    Bold: true,
    Alignment: DataGridViewContentAlignment.MiddleCenter));
```

`RTSpreadsheetFormatBar` provides ready-made formatting actions for the current selection.


## Data validation

`RTSpreadsheetValidation` supports Any, WholeNumber, Decimal, Date, Time, TextLength and List rules with optional bounds, allowed values, blank handling and custom error text. Validation rules are persisted with workbook JSON.

```csharp
sheet.SetCellValidation(1, 1, new RTSpreadsheetValidation(
    RTSpreadsheetValidationKind.Decimal,
    Minimum: 0,
    Maximum: 1000,
    ErrorMessage: "Enter a value between 0 and 1000."));
```

`RTSpreadsheetValidationEdit` and `RTSpreadsheetValidationDialog` provide a ready-made UI. List validation activates edit-time autocomplete from the allowed values.


## Conditional formatting and structure

`RTSpreadsheetConditionalRule` targets an A1 range and supports Equals, NotEquals, numeric/date comparisons, Between, text Contains/StartsWith/EndsWith, IsBlank and IsNotBlank. Rules have style output and `StopIfTrue`, and persist with workbook JSON.

`RTSpreadsheetConditionalFormatEdit` and its dialog build rules visually.

`RTSpreadsheetCommandBar` provides Undo/Redo, Insert/Delete Row/Column and Freeze/Unfreeze Panes. Structural operations remap stored cells, styles, validations and formula references. References removed by a delete operation become `#REF!`.


## Workbook command bar

`RTWorkbookCommandBar` provides ready-made Add/Rename/Delete Sheet, Save/Open JSON workbook, and Import/Export CSV actions. It attaches to `RTWorkbookControl` and follows application localization.

```csharp
var workbook = new RTWorkbookControl();
var commands = new RTWorkbookCommandBar { Dock = DockStyle.Top };
commands.Attach(workbook);
```


## Formula reference rules

References may be relative or mixed/absolute: `A1`, `$A1`, `A$1`, `$A$1`. Fill Down/Right changes only the relative row/column parts. Insert/Delete Row/Column structurally remap references even when they are absolute, while reference-looking text inside string literals is left unchanged.

Additional functions include:

- logical: `IF`, `AND`, `OR`, `NOT`
- dynamic dates: `TODAY`, `NOW`
- text: `CONCAT`, `LEN`, `LEFT`, `RIGHT`, `MID`, `UPPER`, `LOWER`, `TEXT`
- dates: `DATE`, `YEAR`, `MONTH`, `DAY`


## XLSX interoperability

`RTXlsxWorkbookSerializer` reads and writes standard `.xlsx` files directly with ZIP/Open XML primitives; it does not require Microsoft Excel, Office Interop, EPPlus, ClosedXML or another spreadsheet package.

```csharp
RTXlsxWorkbookSerializer.Write("report.xlsx", workbook);
RTXlsxWorkbookSerializer.Read("report.xlsx", workbook);
```

The XLSX bridge preserves multiple sheets, scalar values, booleans, Gregorian DateTime values, formulas, merged ranges, local named ranges, external hyperlinks, classic Excel notes/comments, data validation and conditional formatting. Notes are written with a comments part plus the legacy VML drawing required by desktop Excel. Whole/decimal/date/time/text-length/list validation rules and the supported RT conditional operators are mapped to standard worksheet XML and differential styles. Shared strings are accepted on import. Native RT JSON remains the richer format for view state, protection policy and RT-specific metadata.


## Merge and protection

`MergeSelection()`, `Merge(range)` and `UnmergeAt(address)` provide visual merged cells. Merged ranges are persisted in the native workbook JSON and are remapped when rows/columns are inserted or deleted.

Cell styles include `Locked`. Protecting a sheet prevents UI editing of locked cells and can independently allow formatting or structural row/column operations.

```csharp
sheet.UpdateSelectionStyle(s => s with { Locked = false });
sheet.Protect("demo-password", allowFormatCells: false, allowStructure: false);

// Later:
bool accepted = sheet.Unprotect("demo-password");
```

Protection passwords are salted and PBKDF2-hashed in native JSON. **Sheet protection is an editing guard, not file encryption.** Do not use it to protect secrets in a workbook file.


## Sort, filter and view state

`SortRange` / `SortSelection` sort rows by a selected key column while carrying values, formulas, styles and validation rules. Relative formula references move with their rows; absolute reference components remain absolute. Sorting a range that overlaps merged cells is rejected until the range is unmerged.

`ApplyFilters` accepts multiple `RTSpreadsheetFilter` conditions without mutating source values. `RTSpreadsheetFilterDialog` provides a ready-made filter editor.

`CaptureViewState` / `RestoreViewState` preserve frozen panes, column widths/visibility, manually hidden rows and active filter definitions. Native RT workbook JSON stores this view state.


## Notes and hyperlinks

Cells can carry independent note and hyperlink metadata.

```csharp
sheet.SetCellNote(1, 0, "Review this item before approval.");
sheet.SetCellHyperlink(1, 0, "https://example.com/item/42");

sheet.HyperlinkActivated += (_, e) => {
    // The host decides whether/how to navigate.
};
```

Notes display a corner indicator and tooltip. Hyperlinks use accent/underline presentation and raise `HyperlinkActivated` on double-click. RT WinForms intentionally does not launch arbitrary URLs automatically.

`RTSpreadsheetCellInfoDialog` edits both fields and native RT workbook JSON persists them.


## Named ranges and cross-sheet formulas

Define sheet-local names with `DefineName`:

```csharp
sheet.Model.DefineName("Sales",
    new RTCellRange(new RTCellAddress(1, 3), new RTCellAddress(20, 3)));

sheet.SetCell(22, 3, "=SUM(Sales)");
summary.SetCell(0, 0, "=Sheet1!D23");
summary.SetCell(1, 0, "='Sales 1405'!B2");
```

`RTSpreadsheetNameManager` provides UI for creating/removing names from the current selection. Named ranges and cross-sheet formulas participate in recalculation; workbook-level evaluation includes a cross-sheet circular-reference guard.
