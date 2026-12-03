# RTComboBox

![Concept preview](../images/RTComboBox.svg)

Theme-aware owner-drawn ComboBox that retains native WinForms data binding and accessibility. Drop-down items follow the current RT surface, hover, disabled and RTL colors.

`Searchable` enables native ListItems suggest/append behavior for editable combo styles. `ClearOnEscape` clears the current selection and closes the drop-down.

```csharp
var combo = new RTComboBox {
    DropDownStyle = ComboBoxStyle.DropDown,
    Searchable = true,
    ClearOnEscape = true
};
combo.DataSource = products;
combo.DisplayMember = "Name";
combo.ValueMember = "Id";
```

For the fully RT-owned searchable popup editor use [RTComboEdit](RTComboEdit.md).
