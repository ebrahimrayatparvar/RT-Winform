# Unified RT WinForms Distribution

RT WinForms keeps its implementation modular while exposing one distribution entry point.

## Consumer experience

A consuming application references only:

```xml
<ProjectReference Include="../RT.WinForms/RT.WinForms.csproj" />
```

or, after package publication:

```bash
dotnet add package RT.WinForms
```

That single reference provides the complete suite:

- Core
- Controls
- Grid
- TreeList
- Pivot
- Export
- Charts
- Navigation
- Printing
- Scheduler
- Spreadsheet
- Design support

The component namespaces remain explicit (`RT.WinForms.Controls`, `RT.WinForms.Grid`, and so on) so APIs stay discoverable and maintainable.

## Why the implementation remains modular

A single giant source project or one monolithic DLL would increase compile coupling, slow incremental development, complicate designer isolation and make versioned maintenance harder.

Instead, `src/RT.WinForms/RT.WinForms.csproj` acts as an umbrella project. It references all implementation modules. Project references are transitive, so a developer referencing the umbrella project can compile against every module.

For package distribution, the umbrella project packs the module assemblies into one `RT.WinForms` NuGet package. The package therefore has one installation point while preserving internal assembly boundaries.

## Build and package

```bash
dotnet build src/RT.WinForms/RT.WinForms.csproj -c Release -f net8.0-windows
dotnet pack src/RT.WinForms/RT.WinForms.csproj -c Release
```

The CI workflow builds the unified suite first, then builds the gallery using only that umbrella reference, and finally produces the unified NuGet package.

## Design-time direction

Runtime controls and design-time support remain separate internally. This allows future Visual Studio designer services to evolve without forcing runtime applications to load designer-only behavior.

The public distribution can still expose a single package while internally retaining that separation.
