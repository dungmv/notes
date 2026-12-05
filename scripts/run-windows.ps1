param([switch]$NativeCanvas, [string]$DataDirectory)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$appOutput = if ($NativeCanvas) { 'target/windows-native-app' } else { 'target/windows-app' }
if (!$DataDirectory) { $DataDirectory = Join-Path $root 'target/windows-dev-data' }

& (Join-Path $PSScriptRoot 'build-windows-core.ps1') -Run `
    -NativeCanvas:$NativeCanvas `
    -StandaloneOutput (Join-Path $root $appOutput) `
    -DataDirectory $DataDirectory
