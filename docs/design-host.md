# Out-of-process design host

`RT.WinForms.DesignHost` is a standalone Windows process that browses `RTDesignCatalog`, searches controls and instantiates a selected control on an isolated preview surface. It can also receive a component name as its first command-line argument.

```powershell
dotnet run --project src/RT.WinForms.DesignHost -f net10.0-windows -- RTNumericEdit
```

This gives documentation tools and future Visual Studio integration an out-of-process preview target without loading user controls into the IDE process. It is not a VSIX and does not replace Microsoft's WinForms designer protocol.
