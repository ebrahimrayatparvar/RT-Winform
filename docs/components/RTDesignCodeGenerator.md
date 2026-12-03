# Design Host property inspector and C# generator

![Concept illustration](../images/RTDesignHostInspector.svg)

The standalone Design Host is now composed from RT controls themselves, including `RTPropertyGrid`, themed editors, buttons, split containers and panels. Skin/Density/RTL switches and Copy C# therefore preview the actual suite theme rather than native host chrome. Property edits update the preview immediately.

`RTDesignCodeGenerator.GenerateInitializer` serializes browsable safe primitive properties into a C# object initializer while honoring `DefaultValue` metadata.

```csharp
var code = RTDesignCodeGenerator.GenerateInitializer(button, "saveButton");
Clipboard.SetText(code);
```

This complements the out-of-process catalog and screenshot renderer. It does not claim to replace the Visual Studio WinForms designer protocol.
