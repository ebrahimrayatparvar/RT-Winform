# RT WinForms architecture

![Architecture overview](images/architecture.svg)

RT WinForms is split into small Windows-only assemblies so applications can reference only the functionality they need. The implementation targets .NET 8 and .NET 10 and currently avoids third-party runtime UI dependencies.

## Core contracts

RT.WinForms.Core owns theme profiles, semantic colors, density metrics, rendering helpers, shared animation scheduling, accessibility helpers, application settings, localization and Gregorian/Persian display conversion.

The calendar contract is strict: persisted and queryable values remain typed DateTime / DateOnly. Gregorian is the default display calendar. Switching to Persian changes formatting/parsing only. Persian month ranges are converted to Gregorian half-open ranges; formatted date strings are never the sorting/filtering contract.

## Editors and controls

RT.WinForms.Controls contains compatibility-oriented native wrappers and richer RT-owned controls. Native text engines are retained where they provide IME, clipboard, accessibility and editing behavior, while RT controls own chrome, validation, popups and rendering.

Implemented areas include shaped/gradient/badged buttons, rounded text/memo/masked/numeric/combo/date/time/password editors, local and asynchronous lookup, multi-select/token/image/calculator editors, Gregorian/Persian calendar and date ranges, custom color/font/time pickers, tri-state animated toggle, validation provider, SVG icons, themed dialogs, cards, accordion, layout, wizard, docking/floating, panels, splitters, tabs, sliders, progress and rounded images.

## Data grid

RT.WinForms.Grid is virtual-mode first. It includes typed in-memory data, stable row keys, editable/reorderable sources, async paged providers with cancellation and bounded LRU caching, typed filters, AND/OR/NOT expressions, Excel-style distinct-value filters, quick search, multi-column sorting/grouping, summaries, conditional formatting, column chooser/pinning/layout persistence, repository editors, master-detail (split, inline and async), clipboard, navigation, row drag/drop and search UI.

Data sources expose values on demand; the grid does not create one WinForms control per cell.

## Tree and pivot

RT.WinForms.TreeList flattens only the visible hierarchy into the shared virtual grid. It supports synchronous/asynchronous lazy loading, cancellation, expand/collapse, ancestor-preserving filters, icons, indentation, tri-state checks, inline editing, node movement, drag/drop and descendant summaries.

RT.WinForms.Pivot contains sparse aggregation for Sum/Count/Average/Min/Max, multiple measures, totals, grand totals, source-record drill-down, interactive field selection, multi-level row/column dimensions and calculated measures.

## Visualization

RT.WinForms.Charts contains indexed charts and true numeric-X charts. Both support multiple series; interactive charting adds hit testing, tooltips, clicks, zoom and live point updates. RTXYChartControl also decimates rendered data without mutating its source series.

## Scheduler

RT.WinForms.Scheduler provides Month, Week and Day scheduling views, a ready-made navigator, Gregorian/Persian display-calendar navigation, typed Gregorian DateTime appointments, recurring Daily/Weekly/Monthly/Yearly rules, and optional resource lanes. Recurrences are expanded only for the visible range. The Scheduler module also includes RTGanttControl for hierarchical project tasks, progress, dependency links and Day/Week/Month time scales.

## Spreadsheet

RT.WinForms.Spreadsheet provides a lightweight virtual spreadsheet and multi-sheet workbook without Office runtime dependencies. Cells can store typed values or formulas; date values remain Gregorian DateTime internally while display follows RTCalendar. The formula engine supports arithmetic, comparisons, ranges, common aggregates, IF, circular-reference detection, clipboard fill operations and typed JSON workbook persistence.

## Export and printing

RT.WinForms.Export provides dependency-free CSV and XLSX, independent raster-PDF generation for maximum Persian/RTL fidelity, and a searchable Unicode PDF backend that embeds a caller-supplied TrueType font as a Type0/CIDFont with ToUnicode/ActualText mapping. XLSX uses typed Excel dates by default and exposes explicit display-calendar/ISO text modes.

RT.WinForms.Printing provides paginated Windows print preview and native printer integration. RTGridExportService exports the visible columns of a live grid in display order.

## Navigation and application shell

RT.WinForms.Navigation provides themed forms, a borderless resizable modern form, side navigation, breadcrumb, grouped/collapsible ribbon with shortcuts, menu/context/tool/status strips, splash and notifications.

## Design-time

RT.WinForms.Design exposes a searchable component catalog and presets. RT.WinForms.DesignHost is an out-of-process preview host suitable for documentation tooling and future IDE adapters. Public controls follow normal WinForms property/event patterns and are discoverable from referenced assemblies. A Visual Studio-specific VSIX is intentionally a separate integration product rather than a runtime dependency.

## Documentation contract

Every public component should have English documentation under docs/components, Persian documentation under docs/fa, and—when a visual explanation adds value—a shared conceptual SVG under docs/images. Concept illustrations are not represented as runtime screenshots.

## Performance and release gates

The codebase contains a benchmark harness but no unverified speed claim is made. Release validation should record startup, allocations, working set, frame latency, scroll throughput, query operations and exports on a specified Windows machine at 100/150/200% DPI, LTR/RTL and accessibility modes.

Public NuGet release remains separate from local preview packaging because the repository owner still needs to choose an explicit project license and run the desired validation pipeline.
