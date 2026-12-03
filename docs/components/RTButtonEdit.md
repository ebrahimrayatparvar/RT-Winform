# RTButtonEdit family

![Concept illustration](../images/RTButtonEdit.svg)

- `RTButtonEdit`: rounded text editor with an embedded action button and `ButtonClick`.
- `RTMemoPopupEdit`: edits long text in a larger modal memo surface.
- `RTFilePathEdit`: uses the native Windows file picker and exposes a filter.
- `RTFolderPathEdit`: uses the Windows folder picker.

```csharp
var file = new RTFilePathEdit {
    Filter = "Excel workbook|*.xlsx",
    CheckFileExists = true
};
file.TextChanged += (_, _) => Load(file.Text);
```

The path controls do not open or execute the selected file. They only return the selected path.
