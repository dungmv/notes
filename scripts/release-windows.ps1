param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$outputDirectory = Join-Path $root 'target/windows-release'

& (Join-Path $PSScriptRoot 'build-windows-core.ps1') -Configuration Release -StandaloneOutput $outputDirectory

foreach ($file in 'Notes.exe', 'Notes.pri', 'Microsoft.UI.Xaml.dll', 'notes_ffi.dll', 'NotesRichEditProbe.dll') {
    if (!(Test-Path -LiteralPath (Join-Path $outputDirectory $file) -PathType Leaf)) {
        throw "Missing release file: $file"
    }
}
foreach ($file in 'coreclr.dll', 'clrjit.dll', 'hostfxr.dll', 'Notes.dll') {
    if (Test-Path -LiteralPath (Join-Path $outputDirectory $file)) { throw "Unexpected managed release file: $file" }
}

$files = Get-ChildItem -LiteralPath $outputDirectory -File -Recurse
foreach ($file in $files) {
    if ($file.Extension -eq '.pdb') {
        throw "Unexpected debug symbols in release: $($file.FullName)"
    }
}
$size = ($files | Measure-Object -Property Length -Sum).Sum / 1MB
Write-Output ("Native AOT release ready: {0} ({1:N2} MiB)" -f (Join-Path $outputDirectory 'Notes.exe'), $size)
