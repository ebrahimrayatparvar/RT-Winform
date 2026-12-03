# Design-time support

`RT.WinForms.Design` provides a centralized component catalog and reusable design presets for toolbox/gallery hosts. Standard WinForms public controls remain designer-serializable because their public properties and events use normal WinForms patterns. Visual Studio can discover public controls from referenced RT WinForms assemblies in the Toolbox. `RTDesignCatalog` is also used to build a searchable component gallery.

This module does not depend on Visual Studio SDK packages and therefore does not install custom smart tags or a VSIX. Those features would require a separately versioned Visual Studio extension.
