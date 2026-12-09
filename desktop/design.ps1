<# Carga el contexto de la skill local; no compila ni modifica packs. #>
[CmdletBinding()]
param([string]$Target = 'src/MainWindow.xaml')

$ErrorActionPreference = 'Stop'
$launcher = Join-Path $PSScriptRoot '.agents/skills/impeccable/scripts/impeccable.cmd'
if (-not (Test-Path -LiteralPath $launcher)) { throw 'No se encuentra la skill local de Impeccable.' }
$previousCache = $env:IMPECCABLE_HOME
$previousTracking = $env:DO_NOT_TRACK
Push-Location $PSScriptRoot
try {
    $env:IMPECCABLE_HOME = Join-Path $PSScriptRoot 'build/impeccable-cache'
    $env:DO_NOT_TRACK = '1'
    & $launcher context --target $Target
    if ($LASTEXITCODE -ne 0) { throw "Impeccable finalizó con código $LASTEXITCODE." }
}
finally {
    $env:IMPECCABLE_HOME = $previousCache
    $env:DO_NOT_TRACK = $previousTracking
    Pop-Location
}
