# Architecture and roadmap

## Foundation
Core owns theme tokens and calendar display conversion. Controls use native editing when possible and custom painting for visuals. Global theme/calendar changes are UI-thread operations. Future controls must unsubscribe from events, respect DPI and RTL, support keyboard and UI Automation, and ship documentation and tests. ModernDark, Flat, Classic and HighContrast have initial tokens; Fluent currently shares modern light tokens. No third-party runtime packages are currently required.

## Planned modules
- Editors: TextBox, MaskedEdit, MemoEdit, ComboBox, LookupEdit, SpinEdit, DateEdit popup, TimeEdit, CheckEdit, Radio, Toggle, ColorEdit, FontEdit, validation and repository editors.
- Grid: viewport virtualization, typed data adapters, stable row keys, sorting/filter expression model, grouping, summaries, master-detail, column chooser, pinned columns, drag/drop, conditional formatting, reusable in-place editors, layout persistence and server-side query adapters. Avoid per-cell controls and full data copies; cancel stale queries.
- TreeList: shared grid rendering, flattened visible hierarchy, lazy expansion, check states, node movement and summaries.
- Pivot: separate aggregation engine, typed dimensions/measures, sparse results, drill-down and virtualized matrix.
- Containers: panel, group panel, split, tabs, accordion, dock, layout, ribbon and navigation.
- Dialogs and exports: font/color/message dialogs, print preview, independent XLSX and PDF exporters; evaluate dependencies and licenses before selection. Export typed dates, not formatted strings, with an explicit display-calendar option.
- Design: out-of-process Visual Studio designer integration and toolbox packaging.

## Calendar contract
Gregorian DateTime/DateOnly values remain typed throughout sorting, filtering, grouping, persistence and export. Persian display is a formatting/parsing boundary. Persian month filters must translate to Gregorian half-open date ranges; never compare formatted strings. UTC is appropriate for instants, not date-only values. Future grid/tree/pivot and dialogs must implement this contract; it is not yet integrated.

## Performance gates
Measure release builds on a specified Windows machine; compare identical workloads and settings against native WinForms and licensed competitors. Record startup, allocation, working set, frame latency p50/p95, scroll throughput, sorting/filtering, and export time. Test 10k/100k/1m rows, 100/150/200% DPI, RTL and accessibility. No speed superiority claim until measured. GDI+/TextRenderer first, evaluate Direct2D only after profiling. Cache bounded resources and dispose GDI objects deterministically.

## Delivery phases
1. Foundation, automated build/tests, controls gallery.
2. Editors and shared popup/validation infrastructure.
3. Virtualized grid and data engine.
4. TreeList and Pivot.
5. Containers, dialogs, export, skins and designer.
6. Benchmarks, accessibility, packaging and API documentation.