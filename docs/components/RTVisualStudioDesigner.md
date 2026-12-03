# Optional Visual Studio out-of-process designer companion

![Concept illustration](../images/RTVisualStudioDesigner.svg)

`RT.WinForms.DesignTools` is a separate, optional package for the modern .NET WinForms out-of-process designer. Runtime assemblies reference the designer only by the string name `RTControlDesigner`; they do not reference the Designer SDK package.

The server-side designer provides a selection adorner and smart actions for:

- Apply standard size
- Toggle RTL
- Dock Fill

The package places its server assembly under the WinForms OOP designer package path for .NET 8 and .NET 10. The companion uses Microsoft's prerelease `Microsoft.WinForms.Designer.SDK`, so keep it optional and version it independently from runtime controls.

```powershell
.\scripts\pack.ps1
# Install both the runtime package(s) and RT.WinForms.DesignTools from the local package feed.
```

ProjectReference-based designer discovery is not equivalent to NuGet package discovery in the OOP designer; consume the design companion as a NuGet package when validating Visual Studio integration.
