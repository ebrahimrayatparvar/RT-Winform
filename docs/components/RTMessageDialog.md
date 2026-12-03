# RTMessageDialog

![Concept illustration](../images/RTMessageDialog.svg)

Theme-aware replacement for common message boxes with standard button sets, RT buttons, RTL support, selectable/copyable text, system icons, optional expandable details and an optional checkbox.

```csharp
var result = RTMessageDialog.Show(this, new RTMessageDialogOptions(
    Text: "Delete selected records?",
    Caption: "Confirm",
    Buttons: MessageBoxButtons.YesNo,
    Icon: MessageBoxIcon.Warning,
    Details: diagnostics,
    CheckBoxText: "Do not ask again"));

if (result.Result == DialogResult.Yes && result.CheckBoxValue)
    settings.SkipDeleteConfirmation = true;
```

`RTMessageBox.Show` delegates to this themed dialog while preserving its existing simple signature.
