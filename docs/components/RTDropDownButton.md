# RTDropDownButton and RTSplitButton
Assign a ContextMenuStrip to DropDownMenu. RTDropDownButton opens it when clicked; RTSplitButton separates the primary Click event from the dropdown arrow. Menu ownership remains with the caller.
```csharp
var button = new RTSplitButton { Text = "Save", DropDownMenu = menu };
button.Click += (_, _) => Save();
```