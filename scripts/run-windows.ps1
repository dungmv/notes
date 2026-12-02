$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

& (Join-Path $PSScriptRoot 'build-windows-core.ps1') -Run `
    -StandaloneOutput (Join-Path $root 'target/windows-app') `
    -DataDirectory (Join-Path $root 'target/windows-dev-data')
