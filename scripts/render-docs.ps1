param(
    [string]$Framework = "net10.0-windows",
    [string]$Skin = "ModernLight",
    [switch]$Rtl
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$output = Join-Path $root 'docs/screenshots'
$args = @('run','--project',(Join-Path $root 'src/RT.WinForms.DesignHost'),'-f',$Framework,'--','--render-all','--output-dir',$output,'--skin',$Skin)
if ($Rtl) { $args += '--rtl' }
& dotnet @args
if ($LASTEXITCODE -ne 0) { throw 'Documentation preview rendering failed.' }
Write-Host "Runtime screenshots written to $output"
