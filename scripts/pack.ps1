param([string]$Configuration = "Release")
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$output = Join-Path $root 'artifacts/packages'
$project = Join-Path $root 'src/RT.WinForms/RT.WinForms.csproj'

New-Item -ItemType Directory -Force -Path $output | Out-Null

# RT.WinForms is the single public distribution entry point.
# Its project references keep the implementation modular while the package
# includes all RT.WinForms module assemblies in one NuGet artifact.
dotnet pack $project -c $Configuration -o $output
if ($LASTEXITCODE -ne 0) {
    throw 'Pack failed: RT.WinForms'
}

Write-Host "Unified RT WinForms package: $output"
