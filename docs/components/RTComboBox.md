# RTComboBox

![Concept preview](../images/RTComboBox.svg)
Themed native ComboBox. Supports Items, DataSource, DisplayMember, ValueMember, SelectedValue and SelectedIndexChanged.

```csharp
var combo = new RTComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
combo.Items.AddRange(new object[] { "Active", "Inactive" });
combo.SelectedIndex = 0;
```
Custom dropdown rendering, filtering and lookup virtualization are planned.