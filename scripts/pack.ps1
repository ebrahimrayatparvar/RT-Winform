param([string]$Configuration = "Release")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$output = Join-Path $root 'artifacts/packages'
$modules = @('Core','Controls','Grid','TreeList','Pivot','Export','Charts','Navigation','Printing','Scheduler','Spreadsheet','Design','DesignTools')
foreach ($module in $modules) {
    $project = Join-Path $root "src/RT.WinForms.$module/RT.WinForms.$module.csproj"
    dotnet pack $project -c $Configuration -o $output
    if ($LASTEXITCODE -ne 0) { throw "Pack failed: $module" }
}
Write-Host "Local preview packages: $output"