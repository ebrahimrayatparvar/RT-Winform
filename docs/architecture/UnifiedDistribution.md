# Unified RT WinForms Distribution

RT WinForms keeps its implementation modular while exposing one public distribution entry point.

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

## One package, modular assemblies

The public distribution is **one NuGet package**: `RT.WinForms`.

The implementation deliberately remains split into focused assemblies. A consumer does not install those modules separately. The umbrella project references every module, and the pack target copies the module DLLs and XML documentation files into the same `RT.WinForms.nupkg`.

This gives the suite one installation point without turning the codebase into one giant assembly.

## Why this architecture

A single giant source project or monolithic DLL would increase compile coupling, slow incremental development, complicate designer isolation, and make versioned maintenance harder.

Instead, `src/RT.WinForms/RT.WinForms.csproj` acts as the umbrella project. Project references are transitive, so referencing that project makes the complete suite available during development.

For NuGet distribution, the umbrella project suppresses separate package dependencies and carries the RT WinForms module assemblies as build output inside the same package.

## Build and package

The repository solution includes the umbrella project plus all runtime modules.

To build the unified entry point:

```bash
dotnet build src/RT.WinForms/RT.WinForms.csproj -c Release -f net8.0-windows
```

To create the consumer package:

```powershell
.\scripts\pack.ps1
```

The packaging script packs only:

```text
src/RT.WinForms/RT.WinForms.csproj
```

and produces the single public package under:

```text
artifacts/packages/RT.WinForms.<version>.nupkg
```

No consumer is expected to reference or install individual RT module packages.

## Design-time direction

Runtime controls and design-time support remain separate internally. This allows future Visual Studio designer services to evolve without forcing the source architecture to couple every runtime component to designer-specific behavior.

The public distribution still exposes one package while retaining those internal boundaries.
