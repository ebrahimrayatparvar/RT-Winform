# RT WinForms Toolbox Test

This project exists only for manual Visual Studio WinForms Designer and Toolbox testing.

## Visual Studio setup

1. Open `RT.WinForms.slnx`.
2. Build the solution.
3. In Visual Studio open:
   `Tools > Options > Windows Forms Designer > General`.
4. Enable `Automatically Populate Toolbox`.
5. Open `src/RT.WinForms.ToolboxTest/Form1.cs` in Designer view.
6. Close and reopen the Designer if the Toolbox was already open before the build.
7. Search the Toolbox for `RTButton`, `RTGridControl`, `RTTreeList`, `RTPivotGrid`, `RTChartControl`, `RTSchedulerControl` or `RTSpreadsheetControl`.
8. Drag controls onto the blank form.

Do not use `Choose Toolbox Items > Browse` with the net8.0/net10.0 RT WinForms DLL files. That dialog is the legacy enumeration path and cannot enumerate these modern WinForms assemblies dynamically.

## Why this project references modules directly

`RT.WinForms` is the unified distribution/umbrella project. The actual controls remain in modular assemblies. Visual Studio Toolbox auto-discovery is most reliable for this development test when each UI module is a direct ProjectReference of the WinForms test application.

This host is temporary development infrastructure. The final distribution will provide dedicated Visual Studio design-time/toolbox integration so consumers do not need these direct references.
