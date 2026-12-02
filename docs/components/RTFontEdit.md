# RTFontEdit
A font display and native font chooser. The setter clones the supplied font; the getter returns a caller-owned clone that must be disposed. ValueChanged reports changes. Custom font preview dialog is pending.
```csharp
var editor = new RTFontEdit();
using var chosen = editor.Value;
```