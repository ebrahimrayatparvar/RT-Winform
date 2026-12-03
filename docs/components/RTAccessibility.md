# RTAccessibility

Utility methods for assigning accessible names/descriptions/roles, applying RTL recursively and finding focusable controls that may be missing an accessible label. Native WinForms controls continue using their built-in UI Automation providers.

```csharp
RTAccessibility.Configure(saveButton, "Save order", role: AccessibleRole.PushButton);
var missing = RTAccessibility.FindMissingNames(this).ToArray();
```
