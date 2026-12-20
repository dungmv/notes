
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outputDirectory = Join-Path $root 'target/windows-release'

& (Join-Path $PSScriptRoot 'build-windows-core.ps1') -Configuration Release -StandaloneOutput $outputDirectory

foreach ($file in 'Notes.exe', 'notes_ffi.dll', 'NotesRichEditProbe.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $outputDirectory $file) -PathType Leaf)) {
        throw "Missing release file: $file"
    }
}
Write-Output "Release ready: $(Join-Path $outputDirectory 'Notes.exe')"
