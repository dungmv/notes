param([string]$DataDirectory)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (!$DataDirectory) { $DataDirectory = Join-Path $root 'target/windows-dev-data' }

$build = @{
    Run = $true
    StandaloneOutput = Join-Path $root 'target/windows-app'
    DataDirectory = $DataDirectory
}
& (Join-Path $PSScriptRoot 'build-windows-core.ps1') @build
