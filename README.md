# RT WinForms
An independent Windows Forms component library targeting .NET 8 and .NET 10. Early development, not a production release.

[Persian README](README.fa.md) | [Architecture and roadmap](docs/architecture.md)

## Component documentation
- [RTButton](docs/components/RTButton.md)
- [RTDateEdit](docs/components/RTDateEdit.md)
- [RTTextBox](docs/components/RTTextBox.md)
- [RTComboBox](docs/components/RTComboBox.md)
- [RTSpinEdit](docs/components/RTSpinEdit.md)
- [RTToggleSwitch](docs/components/RTToggleSwitch.md)
- [RTPanel](docs/components/RTPanel.md)

## Run on Windows
Install .NET 8 and .NET 10 SDKs.
```powershell
dotnet run --project src/RT.WinForms.Demo -f net10.0-windows
```

## Verification
```powershell
dotnet run --project tests/RT.WinForms.SmokeTests -f net10.0-windows
```
The initial editors use native editing behavior and global theme colors. Custom chrome and advanced dropdowns are planned. The conceptual design images remain in the original foundation archive. Performance claims require benchmarking.