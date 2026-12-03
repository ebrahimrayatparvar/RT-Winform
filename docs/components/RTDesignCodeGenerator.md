# Design Host property inspector and C# generator

![Concept illustration](../images/RTDesignHostInspector.svg)

The standalone Design Host includes a live `PropertyGrid`, Skin/Density/RTL switches and a Copy C# command. Property edits update the preview immediately.

`RTDesignCodeGenerator.GenerateInitializer` serializes browsable safe primitive properties into a C# object initializer while honoring `DefaultValue` metadata.

```csharp
var code = RTDesignCodeGenerator.GenerateInitializer(button, "saveButton");
Clipboard.SetText(code);
```

This complements the out-of-process catalog and screenshot renderer. It does not claim to replace the Visual Studio WinForms designer protocol.
