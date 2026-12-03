# RTCommandBindingManager

یک Command می‌تواند همزمان Button، MenuItem، ToolBar و Shortcut فرم را کنترل کند تا Click handler و منطق Enabled/Checked تکرار نشود.

`RTCommand` اکنون علاوه بر Caption و Execute دارای Shortcut، شرط Enabled، شرط Checked و Caption پویا است.

```csharp
using var bindings = new RTCommandBindingManager();
bindings.Bind(saveButton, commands, "document.save");
bindings.Bind(saveMenuItem, commands, "document.save");
bindings.AttachShortcuts(this, commands);
```

به‌صورت پیش‌فرض stateها در Application Idle سبک Refresh می‌شوند. در صورت نیاز می‌توان `AutoRefreshOnIdle=false` کرد و `Refresh()` را دستی فراخوانی کرد. در پایان عمر Form، Binding Manager باید Dispose شود.
